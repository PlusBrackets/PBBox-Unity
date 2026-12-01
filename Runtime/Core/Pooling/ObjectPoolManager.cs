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
    public class PbObjectPoolManager : IPoolManager, ISingletonDestroyHandler
    {
        private Dictionary<Type, IObjectPool> _pools = new Dictionary<Type, IObjectPool>();
        private Dictionary<object, IObjectPool> _keyedPools = new Dictionary<object, IObjectPool>();


        public bool RegisterPool<T>(IObjectPool<T> pool) where T : class
        {
            if (_pools.TryAdd(typeof(T), pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for type {typeof(T)}. A pool for this type already exists.", nameof(PbObjectPoolManager), Log.PBBoxLoggerName);
            return false;
        }

        public bool RegisterPool<T>(object key, IObjectPool<T> pool) where T : class
        {
            if (_keyedPools.TryAdd(key, pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for key {key}. A pool for this key already exists.", nameof(PbObjectPoolManager), Log.PBBoxLoggerName);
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
                Log.Error($"Unregister pool for key {key} but the pool is of a different type.", nameof(PbObjectPoolManager), Log.PBBoxLoggerName);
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
                return pool;
            }
            pool = createPoolFunc?.Invoke();
            if (pool != null)
            {
                if (RegisterPool(pool))
                {
                    return pool;
                }
                else if (pool is IDisposable disposable)
                {
                    disposable.Dispose();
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
                    return pool;
                }
                Log.Error($"Failed to get pool for key {key}. The existing pool is of a different type.", nameof(PbObjectPoolManager), Log.PBBoxLoggerName);
                return null;
            }
            pool = createPoolFunc?.Invoke();
            if (pool != null)
            {
                if (RegisterPool(key, pool))
                {
                    return pool;
                }
                else if (pool is IDisposable disposable)
                {
                    disposable.Dispose();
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
        }

        void ISingletonDestroyHandler.OnDestroyAsSingleton()
        {
            foreach (var pool in _pools.Values)
            {
                if (pool is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                else
                {
                    pool.Clear();
                }
            }
            foreach (var pool in _keyedPools.Values)
            {
                if (pool is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                else
                {
                    pool.Clear();
                }
            }
            _pools = null;
            _keyedPools = null;
        }
    }
}