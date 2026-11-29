using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Properties;
using PBBox.Pool;

namespace PBBox
{
    /// <summary>
    /// 基础的对象池实现，支持空闲对象过期和自动修剪
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class ObjectPool<T> : IObjectPool<T>, IObjectPool, IIdleExpiringObjectPool, IDisposable where T : class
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
        private readonly int _maxSize;
        private readonly Func<T> _createFunc;
        private readonly Action<T> _onRent;
        private readonly Action<T> _onReturn;
        private readonly Action<T> _onDestroy;

        private T _cachedItem;
        private IClock _clock;
        private float _idleTimeout;

        IClock IIdleExpiringObjectPool.Clock => _clock;
        float IIdleExpiringObjectPool.IdleTimeout => _idleTimeout;
        bool IIdleExpiringObjectPool.IsAutoTrimExpired { get; set; } = false;
        public int Count => _pool.Count + (_cachedItem != null ? 1 : 0);

        /// <summary>
        /// 初始化一个新的对象池实例
        /// </summary>
        /// <param name="createFunc"></param>
        /// <param name="onRent"></param>
        /// <param name="onReturn"></param>
        /// <param name="onDestroy"></param>
        /// <param name="defaultCapacity"></param>
        /// <param name="maxSize"></param>
        /// <param name="idleTimeoutSec">空闲对象的超时时间，单位为秒</param>
        /// <param name="customClock">自定义Clock，若为空则使用默认的Clocks.StopwatchCached</param>
        /// <exception cref="ArgumentNullException"></exception>
        public ObjectPool(Func<T> createFunc, Action<T> onRent = null, Action<T> onReturn = null, Action<T> onDestroy = null, int defaultCapacity = 10, int maxSize = 10000, float idleTimeoutSec = 600f, IClock customClock = null)
        {
            _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
            _pool = new List<Entry>(defaultCapacity);
            _clock = customClock ?? Clocks.StopwatchCached;
            _onRent = onRent;
            _onReturn = onReturn;
            _onDestroy = onDestroy;
            _maxSize = maxSize;
            _idleTimeout = idleTimeoutSec;
        }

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
            if(obj is IPoolObjectOnRentHandler handler)
            {
                handler.OnRent();
            }
            _onRent?.Invoke(obj);
            return obj;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Return(T obj)
        {
            if (obj is IPoolObjectOnReturnHandler handler)
            {
                handler.OnReturn();
            }
            _onReturn?.Invoke(obj);
            if (_cachedItem == null)
            {
                _cachedItem = obj;
            }
            else if (_pool.Count < _maxSize)
            {
                _pool.Add(new Entry(obj, _clock.Now));
            }
            else
            {
                _onDestroy?.Invoke(obj);
#if UNITY_EDITOR || PB_TEST_LOG
                Log.Warning($"Object pool reached max size of {_maxSize}. Object will not be added to the pool.", "ObjectPool", Log.PBBoxLoggerName);
#endif
            }
        }

        public void PreCreate(int count)
        {
            if (count <= 0)
            {
                return;
            }
            _cachedItem = _createFunc();
            for (int i = 1; i < count && _pool.Count < _maxSize; i++)
            {
                _pool.Add(new Entry(_createFunc(), _clock.Now));
            }
        }

        void IObjectPool.Return(object obj)
        {
            Return((T)obj);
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

        public int TrimExpired(int maxDestroyCount = 0)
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
                if (now - _pool[i].ReturnedAt < _idleTimeout || destroyedCount >= maxDestroyCount)
                {
                    break;
                }
                _onDestroy?.Invoke(_pool[i].Item);
                destroyedCount++;
            }
            if (destroyedCount > 0)
            {
                _pool.RemoveRange(0, destroyedCount);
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

        /// <summary>
        /// 设置是否自动修剪过期对象，若为true，则会定期检查并移除过期对象
        /// </summary>
        /// <param name="autoTrim"></param>
        public void SetAutoTrimExpried(bool autoTrim)
        {
            if (autoTrim)
            {
                ObjectPools.RegisterAutoTrimExpried(this);
            }
            else
            {
                ObjectPools.UnregisterAutoTrimExpried(this);
            }
        }

        public void Dispose()
        {
            ObjectPools.UnregisterAutoTrimExpried(this);
            Clear();
        }
    }
}