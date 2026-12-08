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
    /// 对象池集合，用于根据键管理不同类型的对象池
    /// </summary>
    public sealed class ObjectPoolHub<TKey> : IPoolHub<TKey>, IDisposable
    {
        private Dictionary<TKey, IObjectPool> _pools = new Dictionary<TKey, IObjectPool>();

        public bool RegisterPool<T>(TKey key, IObjectPool<T> pool) where T : class
        {
            if (_pools.TryAdd(key, pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for key {key}. A pool for this key already exists.", nameof(ObjectPoolHub<TKey>), Log.PBBoxLoggerName);
            return false;
        }

        public bool UnregisterPool<T>(TKey key, out IObjectPool<T> pool) where T : class
        {
            if (!_pools.TryGetValue(key, out var removedPool))
            {
                pool = null;
                return false;
            }
            if (removedPool is not IObjectPool<T> typedPool)
            {
                Log.Error($"Unregister pool for key {key} but the pool is of a different type.", nameof(ObjectPoolHub<TKey>), Log.PBBoxLoggerName);
                pool = null;
                return false;
            }
            pool = typedPool;
            var result = _pools.Remove(key);
            return result;
        }

        private IObjectPool<T> GetPool<T>(TKey key) where T : class
        {
            if (_pools.TryGetValue(key, out var existingPool))
            {
                if (existingPool is IObjectPool<T> typedPool)
                {
                    if (!typedPool.IsDisposed)
                    {
                        return typedPool;
                    }
                    else
                    {
                        Log.Warning($"Pool for key {key} is disposed. Unregistering it.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                        UnregisterPool<T>(key, out var _);
                    }
                }
                else
                {
                    throw new InvalidOperationException($"Failed to get pool for key {key}. The existing pool is of a different type.");
                }
            }
            return null;
        }

        public IObjectPool<T> GetOrCreatePool<T>(TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            IObjectPool<T> pool = GetPool<T>(key);
            if (pool == null)
            {
                pool = createPoolFunc?.Invoke();
                if (pool != null)
                {
                    if (RegisterPool<T>(key, pool))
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

        public IObjectPool<T> GetOrCreatePool<T,T2>(TKey key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            IObjectPool<T> pool = GetPool<T>(key);
            if (pool == null)
            {
                pool = createPoolFunc?.Invoke(template);
                if (pool != null)
                {
                    if (RegisterPool<T>(key, pool))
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
            var pool = GetOrCreatePool<T>(key);
            if (pool != null)
            {
                pool.Return(obj);
                return true;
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
        }

        public void Dispose()
        {
            DisposePools();
            _pools = null;
        }
    }
}