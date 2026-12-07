/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using PBBox.Core.Singletons;

namespace PBBox.Core.Pooling
{
    
    public sealed class ObjectPoolHub<TKey>: IPoolHub<TKey>, IDisposable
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

        public IObjectPool<T> GetOrCreatePool<T>(TKey key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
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
            return GetOrCreatePool<T>(key, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(TKey key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool<T>(key, template, createPoolFunc)?.Rent();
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

        public void ClearPool(TKey key)
        {
            if (_pools.TryGetValue(key, out var pool))
            {
                pool.Clear();
            }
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

    /// <summary>
    /// 对象池管理器
    /// </summary>
    public sealed class ObjectPoolManager : IPoolManager, ISingletonDestroyHandler, IDisposable
    {
        //TODO 使用ObjectPoolHub实现manager
        private Dictionary<Type, IObjectPool> _pools = new Dictionary<Type, IObjectPool>();
        private Dictionary<object, IObjectPool> _keyedPools = new Dictionary<object, IObjectPool>();
        private Dictionary<int, IObjectPool> _intKeyedPools = new Dictionary<int, IObjectPool>();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool RegisterPoolInternal<T, TKey>(Dictionary<TKey, IObjectPool> poolDictionary, TKey key, IObjectPool<T> pool) where T : class
        {
            if (poolDictionary.TryAdd(key, pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for key {key}. A pool for this key already exists.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool UnregisterPoolInternal<T, TKey>(Dictionary<TKey, IObjectPool> poolDictionary, TKey key, out IObjectPool<T> pool) where T : class
        {
            if (!poolDictionary.TryGetValue(key, out var removedPool))
            {
                pool = null;
                return false;
            }
            if (removedPool is not IObjectPool<T> typedPool)
            {
                Log.Error($"Unregister pool for key {key} but the pool is of a different type.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                pool = null;
                return false;
            }
            pool = typedPool;
            var result = poolDictionary.Remove(key);
            return result;
        }

        public bool RegisterPool<T>(IObjectPool<T> pool) where T : class => RegisterPoolInternal(_pools, typeof(T), pool);
        public bool RegisterPool<T>(object key, IObjectPool<T> pool) where T : class => RegisterPoolInternal(_keyedPools, key, pool);
        public bool RegisterPool<T>(int key, IObjectPool<T> pool) where T : class => RegisterPoolInternal(_intKeyedPools, key, pool);

        public bool UnregisterPool<T>(out IObjectPool<T> pool) where T : class => UnregisterPoolInternal(_pools, typeof(T), out pool);
        public bool UnregisterPool<T>(object key, out IObjectPool<T> pool) where T : class => UnregisterPoolInternal(_keyedPools, key, out pool);
        public bool UnregisterPool<T>(int key, out IObjectPool<T> pool) where T : class => UnregisterPoolInternal(_intKeyedPools, key, out pool);

        private IObjectPool<T> GetOrCreatePoolInternal<T, TKey>(Dictionary<TKey, IObjectPool> poolDictionary, TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            if (poolDictionary.TryGetValue(key, out var existingPool))
            {
                if (existingPool is IObjectPool<T> typedPool)
                {
                    if (!typedPool.IsDisposed)
                    {
                        return typedPool;
                    }
                    else
                    {
                        Log.Warning($"Pool for key {key} is disposed. Creating a new one.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                        UnregisterPoolInternal<T, TKey>(poolDictionary, key, out var _);
                    }
                }
                else
                {
                    throw new InvalidOperationException($"Failed to get pool for key {key}. The existing pool is of a different type.");
                }
            }
            IObjectPool<T> pool = createPoolFunc?.Invoke();
            if (pool != null)
            {
                if (RegisterPoolInternal(poolDictionary, key, pool))
                {
                    return pool;
                }
                else
                {
                    pool.Dispose();
                }
            }
            return null;
        }
        
        private IObjectPool<T> GetOrCreatePoolInternal<T, TKey>(Dictionary<TKey, IObjectPool> poolDictionary, TKey key, T template, Func<T, IObjectPool<T>> createPoolFunc) where T : class
        {
            if (poolDictionary.TryGetValue(key, out var existingPool))
            {
                if (existingPool is IObjectPool<T> typedPool)
                {
                    if (!typedPool.IsDisposed)
                    {
                        return typedPool;
                    }
                    else
                    {
                        Log.Warning($"Pool for key {key} is disposed. Creating a new one.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                        UnregisterPoolInternal<T, TKey>(poolDictionary, key, out var _);
                    }
                }
                else
                {
                    Log.Error($"Failed to get pool for key {key}. The existing pool is of a different type.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                    return null;
                }
            }
            IObjectPool<T> pool = createPoolFunc?.Invoke(template);
            if (pool != null)
            {
                if (RegisterPoolInternal(poolDictionary, key, pool))
                {
                    return pool;
                }
                else
                {
                    pool.Dispose();
                }
            }
            return null;
        }

        public IObjectPool<T> GetOrCreatePool<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePoolInternal(_pools, typeof(T), createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePoolInternal(_keyedPools, key, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePoolInternal(_intKeyedPools, key, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T>(T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePoolInternal(_pools, typeof(T), template, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T>(object key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePoolInternal(_keyedPools, key, template, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T>(int key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
            => GetOrCreatePoolInternal(_intKeyedPools, key, template, createPoolFunc);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(key, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(key, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(template, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(object key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(key, template, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(int key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetOrCreatePool(key, template, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(T obj) where T : class
        {
            var pool = GetOrCreatePool<T>();
            if (pool != null)
            {
                pool.Return(obj);
                return true;
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(object key, T obj) where T : class
        {
            var pool = GetOrCreatePool<T>(key);
            if (pool != null)
            {
                pool.Return(obj);
                return true;
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(int key, T obj) where T : class
        {
            var pool = GetOrCreatePool<T>(key);
            if (pool != null)
            {
                pool.Return(obj);
                return true;
            }
            return false;
        }

        public void ResetAllPools()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Clear();
            }
            foreach (var pool in _keyedPools.Values)
            {
                pool.Clear();
            }
            foreach (var pool in _intKeyedPools.Values)
            {
                pool.Clear();
            }
        }

        private void DisposeInternal()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Dispose();
            }
            foreach (var pool in _keyedPools.Values)
            {
                pool.Dispose();
            }
            foreach (var pool in _intKeyedPools.Values)
            {
                pool.Dispose();
            }
            _pools = null;
            _keyedPools = null;
            _intKeyedPools = null;
        }

        void ISingletonDestroyHandler.OnDestroyAsSingleton()
        {
            DisposeInternal();
        }

        public void Dispose()
        {
            if (this == IPoolManager.InstanceRaw)
            {
                IPoolManager.Destroy();
            }
            else
            {
                DisposeInternal();
            }
        }
    }
}