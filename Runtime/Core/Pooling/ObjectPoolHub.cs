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
    /// 对象池集合，用于根据键管理不同类型的对象池，调用时如果是热路径，推荐先获取确定实现类型的Pool实例缓存后，再进行操作。
    /// </summary>
    public sealed class ObjectPoolHub<TKey> : IPoolHub<TKey>, IDisposable
    {
        private Dictionary<TKey, IObjectPool> _pools = new Dictionary<TKey, IObjectPool>();
        private Dictionary<TKey, int> _poolReferenceCounts = new Dictionary<TKey, int>();

        public bool IsDisposed { get; private set; } = false;

        public ObjectPoolHub<TKey> WithRegisterPool(TKey key, IObjectPool pool)
        {
            RegisterPool(key, pool);
            return this;
        }

        public bool RegisterPool(TKey key, IObjectPool pool)
        {
            if (_pools.TryAdd(key, pool))
            {
                _poolReferenceCounts[key] = 0;
                return true;
            }
            Log.Error($"Failed to register pool for key {key}. A pool for this key already exists.", nameof(ObjectPoolHub<TKey>), Log.PBBoxLoggerName);
            return false;
        }

        public TPool UnregisterPool<TPool>(TKey key, TPool pool = null) where TPool : class, IObjectPool
        {
            if (!_pools.TryGetValue(key, out var removedPool))
            {
                return null;
            }
            if (pool != null && removedPool != pool || removedPool is not TPool)
            {
                Log.Error($"Failed to unregister pool for key {key}. The provided pool does not match the registered pool.", nameof(ObjectPoolHub<TKey>), Log.PBBoxLoggerName);
                return null;
            }
            var result = _pools.Remove(key);
            _poolReferenceCounts.Remove(key);
            return removedPool as TPool;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private TPool GetPool<T, TPool>(TKey key) where TPool : class, IObjectPool<T> where T : class
        {
            if (_pools.TryGetValue(key, out var existingPool))
            {
                if (existingPool is TPool typedPool)
                {
                    if (!typedPool.IsDisposed)
                    {
                        return typedPool;
                    }
                    Log.Warning($"Pool for key {key} is disposed. Unregistering it.", nameof(ObjectPoolHub<TKey>), Log.PBBoxLoggerName);
                    //UnregisterPool(key);
                    _pools.Remove(key);
                    _poolReferenceCounts.Remove(key);
                }
                else
                {
                    throw new InvalidOperationException($"Failed to get pool for key {key}. The existing pool is of a different type [{existingPool.GetType()}].");
                }
            }
            return null;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TPool GetOrCreatePool<T, TPool>(TKey key, Func<TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
        {
            TPool pool = GetPool<T, TPool>(key);
            if (pool == null)
            {
                pool = createPoolFunc?.Invoke();
                if (pool != null)
                {
                    if (RegisterPool(key, pool))
                    {
                        return pool;
                    }
                    else
                    {
                        pool.Dispose();
                        throw new InvalidOperationException($"Failed to register pool for key {key}. A pool for this key already exists.");
                    }
                }
            }
            return pool;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TPool GetOrCreatePool<T, T2, TPool>(TKey key, T2 template, Func<T2, TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
        {
            TPool pool = GetPool<T, TPool>(key);
            if (pool == null)
            {
                pool = createPoolFunc?.Invoke(template);
                if (pool != null)
                {
                    if (RegisterPool(key, pool))
                    {
                        return pool;
                    }
                    else
                    {
                        pool.Dispose();
                        throw new InvalidOperationException($"Failed to register pool for key {key}. A pool for this key already exists.");
                    }
                }
            }
            return pool;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObjectPool<T> GetOrCreatePool<T>(TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePool<T, IObjectPool<T>>(key, createPoolFunc);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObjectPool<T> GetOrCreatePool<T, T2>(TKey key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePool<T, T2, IObjectPool<T>>(key, template, createPoolFunc);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(key, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T,T2>(TKey key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(key, template, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(TKey key, T obj) where T : class
        {
            var pool = GetPool<T, IObjectPool<T>>(key);
            if (pool != null)
            {
                return pool.Return(obj);
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]        
        public bool Return(TKey key, object obj)
        {
            if (_pools.TryGetValue(key, out var pool))
            {
                if (!pool.IsDisposed)
                {
                    return pool.Return(obj);
                }
                Log.Warning($"Pool for key {key} is disposed. Unregistering it.", nameof(ObjectPoolHub<TKey>), Log.PBBoxLoggerName);
                _pools.Remove(key);
                _poolReferenceCounts.Remove(key);
            }
            return false;
        }

        public void ClearPools()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Clear();
            }
        }

        public void DisposePools()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Dispose();
            }
            _pools.Clear();
            _poolReferenceCounts.Clear();
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            DisposePools();
            _pools = null;
            _poolReferenceCounts = null;
        }

        public int IncrementPoolReferenceCount(TKey key)
        {
            if (_poolReferenceCounts.ContainsKey(key))
            {
                int count = ++_poolReferenceCounts[key];
                return count;
            }
            return -1;
        }

        public int DecrementPoolReferenceCount(TKey key)
        {
            if (_poolReferenceCounts.TryGetValue(key, out var count))
            {
                if (count <= 0)
                {
                    throw new InvalidOperationException($"Attempted to decrement reference count for pool with key {key} below zero.");
                }
                _poolReferenceCounts[key]--;
                //if(count == 1)
                //{
                //    //TODO 发送引用计数为零的通知
                //}
                return count - 1;
            }
            return -1;
        }

        public int GetPoolReferenceCount(TKey key)
        {
            if(_poolReferenceCounts.TryGetValue(key, out var count))
            {
                return count;
            }
            return -1;
        }


    }
}