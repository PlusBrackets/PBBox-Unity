using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Pool;

namespace PBBox
{
    public static partial class ObjectPools
    {
        private static readonly Dictionary<Type, IObjectPool> _pools = new Dictionary<Type, IObjectPool>();
        private static readonly Dictionary<string, IObjectPool> _namedPools = new Dictionary<string, IObjectPool>();

        #region Typed Pools
        public static bool RegisterPool<T>(IObjectPool<T> pool) where T : class
        {
            if (_pools.TryAdd(typeof(T), pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool for type {typeof(T)}. A pool for this type already exists.", "ObjectPools", Log.PBBoxLoggerName);
            return false;
        }

        public static bool UnregisterPool<T>() where T : class
        {
            return _pools.Remove(typeof(T));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IObjectPool<T> GetOrCreatePool<T>(Func<IObjectPool<T>> createPoolFunc) where T : class
        {
            if (_pools.TryGetValue(typeof(T), out var pool))
            {
                return pool as IObjectPool<T>;
            }
            var newPool = createPoolFunc.Invoke();
            if (RegisterPool(newPool))
            {
                return newPool;
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IObjectPool<T> GetPool<T>() where T : class
        {
            if (_pools.TryGetValue(typeof(T), out var pool))
            {
                return pool as IObjectPool<T>;
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Rent<T>() where T : class
        {
            if (_pools.TryGetValue(typeof(T), out var pool))
            {
                return (pool as IObjectPool<T>).Rent();
            }
            Log.Error($"Failed to rent object of type {typeof(T)}. No pool for this type exists.", "ObjectPools", Log.PBBoxLoggerName);
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(out T obj) where T : class
        {
            obj = Rent<T>();
            if (obj != null)
            {
                return new PooledObject(obj, GetPool<T>());
            }
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Return<T>(T obj) where T : class
        {
            if (_pools.TryGetValue(typeof(T), out var pool))
            {
                (pool as IObjectPool<T>).Return(obj);
                return true;
            }
            return false;
        }
        #endregion

        #region Named Pools
        public static bool RegisterPool<T>(string name, IObjectPool<T> pool) where T : class
        {
            if (_namedPools.TryAdd(name, pool))
            {
                return true;
            }
            Log.Error($"Failed to register pool with name {name}. A pool with this name already exists.", "ObjectPools", Log.PBBoxLoggerName);
            return false;
        }

        public static bool UnregisterPool(string name)
        {
            return _namedPools.Remove(name);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IObjectPool<T> GetOrCreatePool<T>(string name, Func<IObjectPool<T>> createPoolFunc) where T : class
        {
            if (_namedPools.TryGetValue(name, out var pool))
            {
                return pool as IObjectPool<T>;
            }
            var newPool = createPoolFunc();
            if (RegisterPool(name, newPool))
            {
                return newPool;
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IObjectPool<T> GetPool<T>(string name) where T : class
        {
            if (_namedPools.TryGetValue(name, out var pool))
            {
                return pool as IObjectPool<T>;
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Rent<T>(string poolName) where T : class
        {
            if (_namedPools.TryGetValue(poolName, out var pool))
            {
                return (pool as IObjectPool<T>).Rent();
            }
            Log.Error($"Failed to rent object of type {typeof(T)} from pool {poolName}. No pool for this type exists.", "ObjectPools", Log.PBBoxLoggerName);
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(string poolName, out T obj) where T : class
        {
            obj = Rent<T>(poolName);
            if (obj != null)
            {
                return new PooledObject(obj, GetPool<T>(poolName));
            }
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Return<T>(string poolName, T obj) where T : class
        {
            if (_namedPools.TryGetValue(poolName, out var pool))
            {
                (pool as IObjectPool<T>).Return(obj);
                return true;
            }
            return false;
        }

        #endregion

        /// <summary>
        /// 清空所有对象池中的对象。
        /// </summary>
        public static void ClearAllPools()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Clear();
            }
            foreach (var pool in _namedPools.Values)
            {
                pool.Clear();
            }
        }
    }
}