/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Core.Timing;

namespace PBBox.Core.Pooling
{
    /// <summary>
    /// <para>基础的对象池实现，支持空闲对象过期和自动修剪</para>
    /// <para>对象本身可通过实现IPoolRentHandler, IPoolReturnHandler, IPoolHolder接口参与对象池的租用和归还流程</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public sealed partial class ObjectPool<T> : IObjectPool<T>, IObjectPool, ITimeoutCleanupPool, IDisposable where T : class
    {
        #region Fields
        private readonly List<Entry> _pool;
        private readonly int _listMaxSize;
        private readonly Func<T> _createFunc;
        private readonly Action<T> _onRent;
        private readonly Action<T> _onReturn;
        private readonly Action<T> _onDestroy;

        private Entry _cachedItem;
        private IClock _clock;
        private float _idleTimeout;
        private int _expriedMaxDestroyCount;
        private float? _expriedMaxDestroyRatio;

        IClock ITimeoutCleanupPool.Clock => _clock;
        bool ITimeoutCleanupPool.IsRegisteredAutoClearn { get; set; } = false;
        public float IdleTimeout => _idleTimeout;
        public int ClearExpiredMaxDestroyCount
        {
            get => (int)(_expriedMaxDestroyRatio.HasValue ? Math.Min(Math.Max(_expriedMaxDestroyRatio.Value * _pool.Count, 1), _expriedMaxDestroyCount) : _expriedMaxDestroyCount);
        }
        public int Count => _pool.Count + (_cachedItem.IsValid ? 1 : 0);

        public bool IsDisposed { get; private set; } = false;

        #endregion

        #region Constructors
        /// <summary>
        /// 初始化一个新的对象池实例
        /// </summary>
        /// <param name="initialCapacity">池的初始容量</param>
        /// <param name="maxSize">池的最大容量</param>
        /// <exception cref="ArgumentNullException"></exception>
        public ObjectPool(Func<T> createFunc, Action<T> onRent = null, Action<T> onReturn = null, Action<T> onDestroy = null, int initialCapacity = 10, int maxSize = 10000)
        {
            _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
            _pool = new List<Entry>(initialCapacity);
            _onRent = onRent;
            _onReturn = onReturn;
            _onDestroy = onDestroy;
            _listMaxSize = maxSize - 1;

            _idleTimeout = 600f;
            _clock = Clocks.StopwatchCached;

            _expriedMaxDestroyCount = int.MaxValue;
            _expriedMaxDestroyRatio = null;
        }

        public ObjectPool(Func<T> createFunc, ObjectPoolParams poolParams, Action<T> onRent = null, Action<T> onReturn = null, Action<T> onDestroy = null)
        {
            _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
            _pool = new List<Entry>(poolParams.InitialCapacity);
            _onRent = onRent;
            _onReturn = onReturn;
            _onDestroy = onDestroy;
            _listMaxSize = poolParams.MaxSize - 1;

            _idleTimeout = poolParams.IdleTimeoutSec;
            _clock = Clocks.GetClock(poolParams.ClockType, Clocks.StopwatchCached);

            _expriedMaxDestroyCount = poolParams.ExpriedMaxDestroyCount;
            _expriedMaxDestroyRatio = poolParams.ExpriedMaxDestroyRatio > 0f ? poolParams.ExpriedMaxDestroyRatio : null;

            if (poolParams.IsAutoClearExpried)
            {
                SetAutoClearExpried(poolParams.IsAutoClearExpried);
            }
        }

        /// <summary>
        /// 设置超时相关参数
        /// </summary>
        /// <param name="idleTimeoutSec">空闲对象的超时时间，单位为秒，默认600秒</param>
        /// <param name="customClock">自定义Clock，若为空则使用默认的Clocks.StopwatchCached</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ObjectPool<T> SetTimeoutParam(float idleTimeoutSec, IClock customClock = null)
        {
            _idleTimeout = idleTimeoutSec;
            _clock = customClock ?? Clocks.StopwatchCached;
            return this;
        }

        /// <summary>
        /// 设置每次修剪时最大销毁对象比例和数量，比例销毁的最大数量不超过设定数量，设置为null或小于等于0表示不使用比例
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ObjectPool<T> SetExpriedMaxDestroyCount(float? expriedMaxDestroyRatio, int expriedMaxDestroyCount = int.MaxValue)
        {
            _expriedMaxDestroyCount = expriedMaxDestroyCount;
            _expriedMaxDestroyRatio = expriedMaxDestroyRatio.HasValue && expriedMaxDestroyRatio.Value > 0f ? expriedMaxDestroyRatio.Value : null;
            return this;
        }

        /// <summary>
        /// 设置是否自动清理超时对象
        /// </summary>
        /// <param name="enable"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ObjectPool<T> SetAutoClearExpried(bool enable)
        {
            ((ITimeoutCleanupPool)this).SetAutoClearExpried(enable);
            return this;
        }

        public ObjectPool<T> SetParams(ObjectPoolParams poolParams)
        {
            SetTimeoutParam(poolParams.IdleTimeoutSec, Clocks.GetClock(poolParams.ClockType, Clocks.StopwatchCached));
            SetExpriedMaxDestroyCount(poolParams.ExpriedMaxDestroyRatio, poolParams.ExpriedMaxDestroyCount);
            SetAutoClearExpried(poolParams.IsAutoClearExpried);
            return this;
        }
        
        #endregion

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private T CreateNewObj()
        {
            T obj = _createFunc();
            if (obj is IPoolHolder holder)
            {
                holder.BindPool(this, obj);
            }
            return obj;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void DestroyObj(T obj)
        {
            if (obj is IPoolHolder holder)
            {
                holder.BindPool(null, null);
            }
            _onDestroy?.Invoke(obj);
        }

        /// <summary>
        /// 预创建指定数量的对象并加入对象池
        /// </summary>
        /// <param name="count"></param>
        /// <returns></returns>
        public int PreCreate(int count)
        {
            int createdCount = 0;
            if (count > 0)
            {
                if (!_cachedItem.IsValid)
                {
                    var obj = CreateNewObj();
                    if (!ReturnOrDestroy(obj))
                    {
                        return createdCount;
                    }
                    createdCount++;
                    count--;
                }
                for (int i = 0; i < count && _pool.Count < _listMaxSize; i++)
                {
                    var obj = CreateNewObj();
                    if (!ReturnOrDestroy(obj))
                    {
                        break;
                    }
                    createdCount++;
                }
            }
            return createdCount;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent()
        {
            T obj;
            if (_cachedItem.IsValid)
            {
                obj = _cachedItem.Item;
                _cachedItem = default;
            }
            else if (_pool.Count > 0)
            {
                int lastIndex = _pool.Count - 1;
                obj = _pool[lastIndex].Item;
                _pool.RemoveAt(lastIndex);
            }
            else
            {
                obj = CreateNewObj();
            }
            if (obj is IPoolRentHandler handler)
            {
                handler.OnRentFromPool();
            }
            _onRent?.Invoke(obj);
            return obj;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return(T obj)
        {
            if (obj is IPooledVersion pooledVersion)
            {
                pooledVersion.IncrementVersion();
            }
            if (obj is IPoolReturnHandler handler)
            {
                handler.OnReturnToPool();
            }
            _onReturn?.Invoke(obj);
            ReturnOrDestroy(obj);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool ReturnOrDestroy(T obj)
        {
            if (!_cachedItem.IsValid)
            {
                _cachedItem = new Entry(obj, _clock.Now + _idleTimeout * 0.3);
            }
            else if (_pool.Count < _listMaxSize)
            {
                _pool.Add(new Entry(obj, _clock.Now));
            }
            else
            {
                DestroyObj(obj);
#if UNITY_EDITOR || PB_TEST_LOG
                Log.Warning($"Object pool reached max size of {_listMaxSize + 1}. Object will not be added to the pool<{typeof(T).Name}>.", nameof(ObjectPool<T>), Log.PBBoxLoggerName);
#endif
                return false;
            }
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool IObjectPool.Return(object obj)
        {
            if (obj is T t)
            {
                return Return(t);
            }
            else
            {
                Log.Error($"Object of type {obj.GetType()} cannot be returned to this pool<{typeof(T).Name}>.", nameof(ObjectPool<T>), Log.PBBoxLoggerName);
                return false;
            }
            
        }

        public void Clear()
        {
            foreach (var entry in _pool)
            {
                if (entry.Item is IPoolHolder holder)
                {
                    holder.BindPool(null, null);
                }
                _onDestroy?.Invoke(entry.Item);
            }
            if (_cachedItem.IsValid)
            {
                if (_cachedItem.Item is IPoolHolder holder)
                {
                    holder.BindPool(null, null);
                }
                _onDestroy?.Invoke(_cachedItem.Item);
            }
            _cachedItem = default;
            _pool.Clear();
        }

        public int ClearExpired(int maxDestroyCount = int.MaxValue)
        {
            if (_idleTimeout <= 0)
            {
                return 0;
            }
            double now = _clock.Now;
            int destroyedCount = 0;
            maxDestroyCount = maxDestroyCount <= 0 ? int.MaxValue : maxDestroyCount;
            for (int i = 0; i < _pool.Count; i++)
            {
                var entry = _pool[i];
                if (destroyedCount >= maxDestroyCount || !entry.IsExpired(now, _idleTimeout))
                {
                    break;
                }
                DestroyObj(entry.Item);
                destroyedCount++;
            }
            if (destroyedCount > 0)
            {
                _pool.RemoveRange(0, destroyedCount);
            }
            if (destroyedCount < maxDestroyCount && _pool.Count == 0 && _cachedItem.IsValid && _cachedItem.IsExpired(now, _idleTimeout))
            {
                DestroyObj(_cachedItem.Item);
                destroyedCount++;
                _cachedItem = default;
            }
            if (destroyedCount > 0)
            {
                Log.Debug($"Trimmed {destroyedCount} expired objects from the pool<{typeof(T).Name}>.", nameof(ObjectPool<T>), Log.PBBoxLoggerName);
            }
            return destroyedCount;
        }

        public bool Contains(T obj)
        {
            if (_cachedItem.Item == obj)
            {
                return true;
            }
            return _pool.FindLastIndex(entry => entry.Item == obj) >= 0;
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            ObjectPool.UnregisterAutoClearExpried(this);
            Clear();
        }

        private readonly struct Entry
        {
            public readonly T Item;
            public readonly double ReturnedAt;
            public bool IsValid => Item != null;

            public Entry(T item, double returnedAt)
            {
                Item = item;
                ReturnedAt = returnedAt;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsExpired(double now, float idleTimeout) => now - ReturnedAt >= idleTimeout;
        }
    }
}