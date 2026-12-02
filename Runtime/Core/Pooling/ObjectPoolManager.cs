/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Core.Singletons;

namespace PBBox.Core.Pooling
{
    /// <summary>
    /// 对象池管理器
    /// </summary>
    public class ObjectPoolManager : IPoolManager, ISingletonDestroyHandler, IDisposable
    {
        private Dictionary<Type, IObjectPool> _pools = new Dictionary<Type, IObjectPool>();
        private Dictionary<object, IObjectPool> _keyedPools = new Dictionary<object, IObjectPool>();
        private Dictionary<int, IObjectPool> _intKeyedPools = new Dictionary<int, IObjectPool>();


        public bool RegisterPool<T>(IObjectPool<T> pool) where T : class
        {
            if (_pools.TryAdd(typeof(T), pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for type {typeof(T)}. A pool for this type already exists.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
            return false;
        }

        public bool RegisterPool<T>(object key, IObjectPool<T> pool) where T : class
        {
            if (_keyedPools.TryAdd(key, pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for key {key}. A pool for this key already exists.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
            return false;
        }

        public bool RegisterPool<T>(int key, IObjectPool<T> pool) where T : class
        {
            if (_intKeyedPools.TryAdd(key, pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for key {key}. A pool for this key already exists.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
            return false;
        }

        public bool UnregisterPool<T>(out IObjectPool<T> pool) where T : class
        {
            var result = _pools.Remove(typeof(T), out var removedPool);
            pool = removedPool as IObjectPool<T>;
            return result;
        }

        public bool UnregisterPool<T>(object key, out IObjectPool<T> pool) where T : class
        {
            var result = _keyedPools.Remove(key, out var removedPool);
            pool = removedPool as IObjectPool<T>;
            if (result && pool == null)
            {
                Log.Error($"Unregister pool for key {key} but the pool is of a different type.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
            }
            return result;
        }

        public bool UnregisterPool<T>(int key, out IObjectPool<T> pool) where T : class
        {
            var result = _intKeyedPools.Remove(key, out var removedPool);
            pool = removedPool as IObjectPool<T>;
            if (result && pool == null)
            {
                Log.Error($"Unregister pool for key {key} but the pool is of a different type.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
            }
            return result;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObjectPool<T> GetPool<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            IObjectPool<T> pool = null;
            if (_pools.TryGetValue(typeof(T), out var existingPool))
            {
                pool = existingPool as IObjectPool<T>;
                if (!pool.IsDisposed)
                {
                    return pool;
                }
                Log.Warning($"Pool for type {typeof(T).Name} is disposed. Creating a new one.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                UnregisterPool<T>(out var _);
            }
            pool = createPoolFunc?.Invoke();
            if (pool != null)
            {
                if (RegisterPool(pool))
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObjectPool<T> GetPool<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            IObjectPool<T> pool = null;
            if (_keyedPools.TryGetValue(key, out var existingPool))
            {
                if (existingPool is IObjectPool<T> typedPool)
                {
                    pool = typedPool;
                    if (!pool.IsDisposed)
                    {
                        return pool;
                    }
                    Log.Warning($"Pool for key {key} is disposed. Creating a new one.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                    UnregisterPool<T>(key, out var _);
                }
                else
                {
                    Log.Error($"Failed to get pool for key {key}. The existing pool is of a different type.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                    return null;
                }
            }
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
                }
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObjectPool<T> GetPool<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            if (_intKeyedPools.TryGetValue(key, out var existingPool))
            {
                if (existingPool is IObjectPool<T> typedPool)
                {
                    return typedPool;
                }
                Log.Error($"Failed to get pool for key {key}. The existing pool is of a different type.", nameof(ObjectPoolManager), Log.PBBoxLoggerName);
                return null;
            }
            var pool = createPoolFunc?.Invoke();
            if (pool != null)
            {
                if (RegisterPool(key, pool))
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetPool(createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetPool(key, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            return GetPool(key, createPoolFunc)?.Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(T obj) where T : class
        {
            var pool = GetPool<T>();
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
            var pool = GetPool<T>(key);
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
            var pool = GetPool<T>(key);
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