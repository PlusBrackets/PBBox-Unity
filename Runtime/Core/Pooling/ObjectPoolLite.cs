/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace PBBox.Core.Pooling
{
    /// <summary>
    /// 一个轻量级的对象池，池为空时不会创建新的对象，而是返回null
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public sealed class ObjectPoolLite<T> : IObjectPool<T>, IObjectPool, IDisposable where T : class
    {
        private List<T> _pool;
        private readonly int _listMaxSize;
        private T _cachedItem;

        public int Count => _pool.Count + (_cachedItem != null ? 1 : 0);

        public bool IsDisposed { get; private set; } = false;

        public ObjectPoolLite(int initialCapacity = 10, int maxSize = 10000)
        {
            _listMaxSize = maxSize - 1;
            _pool = new List<T>(initialCapacity);
        }

        public void Clear()
        {
            _pool.Clear();
            _cachedItem = null;
        }

        public void Clear(Action<T> onClear)
        {
            if (onClear != null)
            {
                foreach (var item in _pool)
                {
                    onClear.Invoke(item);
                }
                if (_cachedItem != null)
                {
                    onClear.Invoke(_cachedItem);
                }
            }
            _pool.Clear();
            _cachedItem = null;
        }

        public void Dispose()
        {
            Clear();
            IsDisposed = true;
            _pool = null;
        }

        /// <summary>
        /// 移除指定数量的对象，如果提供了removed列表，则将移除的对象添加到该列表中，返回移除的实际数量
        /// </summary>
        public int Remove(int count, List<T> removed = null)
        {
            int removedCount = 0;
            if (removed == null)
            {
                int removeStartIndex = Math.Max(0, _pool.Count - count);
                removedCount = _pool.Count - removeStartIndex;
                _pool.RemoveRange(removeStartIndex, removedCount);
                if (removedCount < count && _cachedItem != null)
                {
                    _cachedItem = null;
                    removedCount++;
                }
            }
            else
            {
                while (removedCount < count && _pool.Count > 0)
                {
                    var lastIndex = _pool.Count - 1;
                    var item = _pool[lastIndex];
                    _pool.RemoveAt(lastIndex);
                    removed.Add(item);
                    removedCount++;
                }
                if (removedCount < count && _cachedItem != null)
                {
                    removed.Add(_cachedItem);
                    _cachedItem = null;
                    removedCount++;
                }
            }
            return removedCount;
        }

        int IObjectPool.PreCreate(int count)
        {
            Log.Error($"ObjectPoolLite<{typeof(T).Name}> does not support pre-creating objects.", nameof(ObjectPoolLite<T>), Log.PBBoxLoggerName);
            return 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent()
        {
            if (_cachedItem != null)
            {
                var item = _cachedItem;
                _cachedItem = null;
                return item;
            }
            if (_pool.Count > 0)
            {
                var lastIndex = _pool.Count - 1;
                var item = _pool[lastIndex];
                _pool.RemoveAt(lastIndex);
                return item;
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryRent(out T obj)
        {
            obj = Rent();
            return obj != null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return(T obj)
        {
            if (!TryReturn(obj))
            {
                Log.Warning($"Object pool reached max size of {_listMaxSize + 1}. Object will not be added to the pool<{typeof(T).Name}>.", nameof(ObjectPoolLite<T>), Log.PBBoxLoggerName);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 尝试将对象返回到对象池，如果池已满则返回false
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryReturn(T obj)
        {
            if (_cachedItem == null)
            {
                _cachedItem = obj;
                return true;
            }
            else if (_pool.Count < _listMaxSize)
            {
                _pool.Add(obj);
                return true;
            }
            return false;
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
                Log.Error($"Object of type {obj.GetType()} cannot be returned to this pool<{typeof(T).Name}>.", nameof(ObjectPoolLite<T>), Log.PBBoxLoggerName);
                return false;
            }
        }
    }
}