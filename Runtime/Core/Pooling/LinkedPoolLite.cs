/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using PBBox.Core.Timing;

namespace PBBox.Core.Pooling
{
    //public interface ILinkedPoolEntry<T> where T : class, ILinkedPoolEntry<T>
    //{
    //    T Next { get; set; }
    //}

    public abstract class LinkedPoolEntry<T> where T : LinkedPoolEntry<T>
    {
        protected internal T Next { get; set; }
    }

    /// <summary>
    /// <para>轻量的LinkedPoolLite，不会识别各类池对象接口，createFunc可设置为null。</para>
    /// <para>使用单向链表实现，可避免超大量对象时的数组分配问题。</para>
    /// <para>一般情况下和ObjectPool的性能差别不大，可作为自定义可过时清理的快速pool的实现参考</para>
    /// </summary>
    public sealed class LinkedPoolLite<T> : IObjectPool<T>, ITimeoutCleanupPool where T : LinkedPoolEntry<T>
    {
        private readonly Func<LinkedPoolLite<T>, T> _createFunc;

        private int _linkedCount = 0;
        private T _linkedHead;
        private int _unusedCount = 0;
        private double _lastUnusedTime = double.PositiveInfinity;
        private IClock _clock;
        private float _idleTimeout;
        // 每次修剪时最大销毁对象数量
        private int _expriedMaxDestroyCount;
        // 每次修剪时最大销毁对象比例，null表示不使用比例
        private float? _expriedMaxDestroyRatio;

        public bool IsDisposed { get; private set; }
        public int Count => _linkedCount;

        public IClock Clock => _clock;
        public float IdleTimeout => _idleTimeout;
        bool ITimeoutCleanupPool.IsRegisteredAutoClearn { get; set; } = false;

        #region Constructors
        /// <summary>
        /// 轻量的LinkedPoolLite，不会识别各类池对象接口，createFunc可设置为null
        /// </summary>
        public LinkedPoolLite(Func<LinkedPoolLite<T>, T> createFunc)
        {
            _createFunc = createFunc;

            _idleTimeout = 600f;
            _clock = Clocks.StopwatchCached;

            _expriedMaxDestroyCount = int.MaxValue;
            _expriedMaxDestroyRatio = null;
        }

        /// <summary>
        /// 轻量的LinkedPoolLite，不会识别各类池对象接口，createFunc可设置为null
        /// </summary>
        public LinkedPoolLite(Func<LinkedPoolLite<T>, T> createFunc, ObjectPoolParams poolParams)
        {
            _createFunc = createFunc;

            SetTimeoutParams(poolParams, false);
            if (poolParams.IsAutoClearExpried)
            {
                this.SetAutoClearExpried(poolParams.IsAutoClearExpried);
            }
        }

        /// <summary>
        /// 设置超时相关参数
        /// </summary>
        /// <param name="idleTimeoutSec">空闲对象的超时时间，单位为秒，默认600秒</param>
        /// <param name="customClock">自定义Clock，若为空则使用默认的Clocks.StopwatchCached</param>
        /// <returns></returns>
        public LinkedPoolLite<T> SetTimeoutParam(float idleTimeoutSec, IClock customClock = null)
        {
            _idleTimeout = idleTimeoutSec;
            _clock = customClock ?? Clocks.StopwatchCached;
            return this;
        }

        /// <summary>
        /// 设置每次修剪时最大销毁对象比例和数量，比例销毁的最大数量不超过设定数量，设置为null或小于等于0表示不使用比例
        /// </summary>
        public LinkedPoolLite<T> SetExpriedMaxDestroyCount(float? expriedMaxDestroyRatio, int expriedMaxDestroyCount = int.MaxValue)
        {
            _expriedMaxDestroyCount = expriedMaxDestroyCount;
            _expriedMaxDestroyRatio = expriedMaxDestroyRatio.HasValue && expriedMaxDestroyRatio.Value > 0f ? expriedMaxDestroyRatio.Value : null;
            return this;
        }

        /// <summary>
        /// 设置对象池的超时相关参数，包括空闲超时时间、Clock类型以及过期对象的最大销毁数量和比例。
        /// </summary>
        /// <param name="applyAutoClearSetting">是否应用自动清理过期对象的设置，默认为true</param>
        /// <returns></returns>
        public LinkedPoolLite<T> SetTimeoutParams(ObjectPoolParams poolParams, bool applyAutoClearSetting = true)
        {

            _idleTimeout = poolParams.IdleTimeoutSec;
            _clock = Clocks.GetClock(poolParams.ClockType) ?? Clocks.StopwatchCached;
            _expriedMaxDestroyCount = poolParams.ExpriedMaxDestroyCount;
            _expriedMaxDestroyRatio = poolParams.ExpriedMaxDestroyRatio > 0f ? poolParams.ExpriedMaxDestroyRatio : null;
            if (applyAutoClearSetting)
            {
                this.SetAutoClearExpried(poolParams.IsAutoClearExpried);
            }
            return this;
        }
        
        #endregion

        public void Clear()
        {
            _linkedHead = null;
            _linkedCount = 0;
            _unusedCount = 0;
            _lastUnusedTime = double.PositiveInfinity;
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            Clear();
            ObjectPool.UnregisterAutoClearExpried(this);
        }

        public int PreCreate(int count)
        {
            if (_createFunc == null)
            {
                throw new InvalidOperationException("Create function is not set.");
            }
            for (int i = 0; i < count; i++)
            {
                var instance = _createFunc(this);
                Return(instance);
            }
            return Count;
        }
        
        public bool TryRent(out T instance)
        {
            if (_linkedHead != null)
            {
                instance = Rent();
                return true;
            }
            instance = default;
            return false;
        }

        public T Rent()
        {
            if (_linkedHead != null)
            {
                var instance = _linkedHead;
                _linkedHead = _linkedHead.Next;
                instance.Next = null;
                _linkedCount--;
                if (_linkedCount < _unusedCount)
                {
                    // 当链表长度小于未使用计数时，更新未使用计数为当前链表长度
                    _unusedCount = _linkedCount;
                    // 并更新超时时间
                    _lastUnusedTime = _clock.Now;
                }
                return instance;
            }
            return _createFunc(this);
        }
        
        public bool Return(T obj)
        {
            obj.Next = _linkedHead;
            _linkedHead = obj;
            _linkedCount++;
            if(_unusedCount == 0 && _linkedCount > 64)
            {
                _unusedCount = _linkedCount;
                // 并更新超时时间
                _lastUnusedTime = _clock.Now - IdleTimeout * 0.5;
            }
            return true;
        }

        public bool Return(object obj)
        {
            if (obj is T instance)
            {
                return Return(instance);
            }
            return false;
        }

        public int ClearExpired(int maxDestroyCount = int.MaxValue)
        {
            int destroyedCount = 0;
            if (_unusedCount == 0 || _clock.Now - _lastUnusedTime < IdleTimeout)
            {
                return 0;
            }

            maxDestroyCount = ObjectPool.CaculateExpriedMaxAllowedDestroyCount(_linkedCount, _expriedMaxDestroyRatio, _expriedMaxDestroyCount, maxDestroyCount);
            _unusedCount = Math.Min(_unusedCount, maxDestroyCount > 0 ? maxDestroyCount : int.MaxValue);

            for (; _unusedCount > 0 && _linkedHead != null; _unusedCount--)
            {
                _linkedHead = _linkedHead.Next;
                _linkedCount--;
                destroyedCount++;
            }
            _unusedCount = _linkedCount;
            return destroyedCount;
        }
    }
}