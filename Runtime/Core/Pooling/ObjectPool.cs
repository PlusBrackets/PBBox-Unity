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
    /// 基础的对象池实现，支持空闲对象过期和自动修剪
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public partial class ObjectPool<T> : IObjectPool<T>, IObjectPool, IIdleExpiringObjectPool, IDisposable where T : class
    {
        private struct Entry
        {
            public readonly T Item;
            public readonly double ReturnedAt;

            public Entry(T item, double returnedAt)
            {
                Item = item;
                ReturnedAt = returnedAt;
            }
        }
        
        private readonly List<Entry> _pool;
        private readonly int _listMaxSize;
        private readonly Func<T> _createFunc;
        private readonly Action<T> _onRent;
        private readonly Action<T> _onReturn;
        private readonly Action<T> _onDestroy;

        private T _cachedItem;
        private IClock _clock;
        private float _idleTimeout;
        private int _trimMaxDestroyCount;
        private float? _trimMaxDestroyRatio;

        IClock IIdleExpiringObjectPool.Clock => _clock;
        float IIdleExpiringObjectPool.IdleTimeout => _idleTimeout;
        bool IIdleExpiringObjectPool.IsRegisterAutoTrimExpired { get; set; } = false;
        int IIdleExpiringObjectPool.TrimMaxDestroyCount
        {
            get => (int)(_trimMaxDestroyRatio.HasValue ? _trimMaxDestroyRatio.Value * _pool.Count : _trimMaxDestroyCount);
        }
        public int Count => _pool.Count + (_cachedItem != null ? 1 : 0);

        /// <summary>
        /// 初始化一个新的对象池实例
        /// </summary>
        /// <param name="createFunc"></param>
        /// <param name="onRent"></param>
        /// <param name="onReturn"></param>
        /// <param name="onDestroy"></param>
        /// <param name="init"></param>
        /// <param name="maxSize"></param>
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
            _trimMaxDestroyCount = int.MaxValue;
            _trimMaxDestroyRatio = null;
            _clock = Clocks.StopwatchCached;
        }

        /// <summary>
        /// 设置超时相关参数
        /// </summary>
        /// <param name="idleTimeoutSec">空闲对象的超时时间，单位为秒，默认600秒</param>
        /// <param name="customClock">自定义Clock，若为空则使用默认的Clocks.StopwatchCached</param>
        /// <returns></returns>
        public ObjectPool<T> SetTrimExpiredParam(float idleTimeoutSec, IClock customClock = null)
        {
            _idleTimeout = idleTimeoutSec;
            _clock = customClock ?? Clocks.StopwatchCached;
            return this;
        }

        /// <summary>
        /// 设置每次修剪时最大销毁对象数量，优先级低于修剪比例
        /// </summary>
        /// <param name="trimMaxDestroyCount"></param>
        /// <returns></returns>
        public ObjectPool<T> SetTrimMaxDestroyCount(int trimMaxDestroyCount)
        {
            _trimMaxDestroyCount = trimMaxDestroyCount;
            return this;
        }
        
        /// <summary>
        /// 设置每次修剪时最大销毁对象比例，优先级高于固定修剪数量，设置为null表示不使用比例
        /// </summary>
        /// <param name="trimMaxDestroyRatio"></param>
        /// <returns></returns>
        public ObjectPool<T> SetTrimMaxDestroyRatio(float? trimMaxDestroyRatio)
        {
            _trimMaxDestroyRatio = trimMaxDestroyRatio;
            return this;
        }

        /// <summary>
        /// 设置是否自动修剪过期对象，若为true，则会定期检查并移除过期对象
        /// </summary>
        /// <param name="autoTrim"></param>
        public ObjectPool<T> SetAutoTrimExpried(bool autoTrim)
        {
            if (autoTrim)
            {
                ObjectPoolHelper.RegisterAutoTrimExpried(this);
            }
            else
            {
                ObjectPoolHelper.UnregisterAutoTrimExpried(this);
            }
            return this;
        }

        /// <summary>
        /// 预创建指定数量的对象并加入对象池
        /// </summary>
        /// <param name="count"></param>
        /// <returns></returns>
        public ObjectPool<T> PreCreate(int count)
        {
            if (count > 0)
            {
                _cachedItem = _createFunc();
                for (int i = 1; i < count && _pool.Count < _listMaxSize; i++)
                {
                    _pool.Add(new Entry(_createFunc(), _clock.Now));
                }
            }
            return this;
        }
        
        void IObjectPool.PreCreate(int count) => PreCreate(count);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent()
        {
            T obj;
            if (_cachedItem != null)
            {
                obj = _cachedItem;
                _cachedItem = null;
            }
            else if (_pool.Count > 0)
            {
                int lastIndex = _pool.Count - 1;
                obj = _pool[lastIndex].Item;
                _pool.RemoveAt(lastIndex);
            }
            else
            {
                obj = _createFunc();
            }
            if (obj is IPoolObjectOnRentHandler handler)
            {
                handler.OnRentFromPool();
            }
            _onRent?.Invoke(obj);
            return obj;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Return(T obj)
        {
            if (obj is IPoolObjectOnReturnHandler handler)
            {
                handler.OnReturnToPool();
            }
            _onReturn?.Invoke(obj);
            if (_cachedItem == null)
            {
                _cachedItem = obj;
            }
            else if (_pool.Count < _listMaxSize)
            {
                _pool.Add(new Entry(obj, _clock.Now));
            }
            else
            {
                _onDestroy?.Invoke(obj);
#if UNITY_EDITOR || PB_TEST_LOG
                Log.Warning($"Object pool reached max size of {_listMaxSize + 1}. Object will not be added to the pool<{typeof(T).Name}>.", nameof(ObjectPool<T>), Log.PBBoxLoggerName);
#endif
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void IObjectPool.Return(object obj)
        {
            if (obj is T t)
            {
                Return(t);
            }
            else
            {
                Log.Error($"Object of type {obj.GetType()} cannot be returned to this pool<{typeof(T).Name}>.", nameof(ObjectPool<T>), Log.PBBoxLoggerName);
            }
            
        }

        public void Clear()
        {
            if (_onDestroy != null)
            {
                foreach (var entry in _pool)
                {
                    _onDestroy.Invoke(entry.Item);
                }
                if (_cachedItem != null)
                {
                    _onDestroy.Invoke(_cachedItem);
                }
            }
            _cachedItem = null;
            _pool.Clear();
        }

        public int TrimExpired(int maxDestroyCount = int.MaxValue)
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
                if (now - entry.ReturnedAt < _idleTimeout || destroyedCount >= maxDestroyCount)
                {
                    break;
                }
                _onDestroy?.Invoke(entry.Item);
                destroyedCount++;
            }
            if (destroyedCount > 0)
            {
                _pool.RemoveRange(0, destroyedCount);
                Log.Debug($"Trimmed {destroyedCount} expired objects from the pool<{typeof(T).Name}>.", nameof(ObjectPool<T>), Log.PBBoxLoggerName);
            }
            return destroyedCount;
        }

        public bool Contains(T obj)
        {
            if (_cachedItem == obj)
            {
                return true;
            }
            return _pool.FindLastIndex(entry => entry.Item == obj) >= 0;
        }

        public void Dispose()
        {
            ObjectPoolHelper.UnregisterAutoTrimExpried(this);
            Clear();
        }
    }
}