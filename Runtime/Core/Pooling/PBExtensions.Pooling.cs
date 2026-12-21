/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Core.Pooling;

namespace PBBox
{
    //对象池的一些拓展方法
    public static partial class PBExtensions
    {
        /// <summary>
        /// 设置对象池是否自动清理超时对象
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T SetAutoClearExpried<T>(this T pool, bool enable) where T : ITimeoutCleanupPool
        {
            if (enable)
            {
                ObjectPool.RegisterAutoClearExpried(pool);
            }
            else
            {
                ObjectPool.UnregisterAutoClearExpried(pool);
            }
            return pool;
        }

        /// <summary>
        /// 尝试注销并释放对象池，如果对象池还有引用且未强制释放，则不会释放
        /// </summary>
        /// <param name="pool">要注销的对象池，如果为 null，则仅根据 key 查找</param>
        public static bool TryUnregisterAndDisposePool<TKey>(this IPoolHub<TKey> hub, TKey key, IObjectPool pool = null, bool forceDispose = false)
        {
            if (!forceDispose)
            {
                if (hub.GetPoolReferenceCount(key) > 0)
                {
                    // 还有引用
                    return false;
                }
            }
            var unregistedPool = hub.UnregisterPool(key, pool);
            if (unregistedPool != null)
            {
                unregistedPool.Dispose();
                return true;
            }
            return false;
        }

        /// <summary>
        /// 从对象池中租用一个对象，并返回对应的 PooledHandle。如果担心接口调用造成的开销，可以直接new PooledHandle(obj, pool)来避免接口调用。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T>(this IObjectPool<T> pool, out T obj) where T : class
        {
            obj = pool.Rent();
            return new PooledHandle<T>(obj, pool);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T>(this ObjectPool<T> pool, out T obj) where T : class
        {
            obj = pool.Rent();
            return new PooledHandle<T>(obj, pool);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T>(this LinkedPoolLite<T> pool, out T obj) where T : class, ILinkedPoolEntry<T>
        {
            obj = pool.Rent();
            return new PooledHandle<T>(obj, pool);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T, TKey>(this IPoolHub<TKey> hub, TKey key, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = hub.GetOrCreatePool(key, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<T>(obj, pool);
            }
            obj = null;
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T, TKey, T2>(this IPoolHub<TKey> hub, TKey key, out T obj, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = hub.GetOrCreatePool(key, template, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<T>(obj, pool);
            }
            obj = null;
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T, TKey>(this ObjectPoolHub<TKey> hub, TKey key, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = hub.GetOrCreatePool(key, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<T>(obj, pool);
            }
            obj = null;
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T, TKey, T2>(this ObjectPoolHub<TKey> hub, TKey key, out T obj, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = hub.GetOrCreatePool(key, template, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<T>(obj, pool);
            }
            obj = null;
            return default;
        }


        #region Type-based PoolHub Extensions
        /// <summary>
        /// 尝试注销并释放对象池，如果对象池还有引用且未强制释放，则不会释放
        /// </summary>
        /// <param name="pool">要注销的对象池，如果为 null，则仅根据 key 查找</param>
        public static bool TryUnregisterAndDisposePool<T>(this IPoolHub<Type> hub, IObjectPool<T> pool = null, bool forceDispose = false) where T : class
            => TryUnregisterAndDisposePool(hub, typeof(T), pool, forceDispose);

        public static int IncrementPoolReferenceCount<T>(this IPoolHub<Type> hub)
            => hub.IncrementPoolReferenceCount(typeof(T));

        public static int DecrementPoolReferenceCount<T>(this IPoolHub<Type> hub)
            => hub.DecrementPoolReferenceCount(typeof(T));

        public static int GetPoolReferenceCount<T>(this IPoolHub<Type> hub)
            => hub.GetPoolReferenceCount(typeof(T));

        public static bool RegisterPool<T>(this IPoolHub<Type> hub, IObjectPool<T> pool) where T : class
            => hub.RegisterPool(typeof(T), pool);

        public static TPool UnregisterPool<T, TPool>(this IPoolHub<Type> hub, TPool pool = null) where TPool : class, IObjectPool<T> where T : class
            => hub.UnregisterPool(typeof(T), pool);

        public static IObjectPool<T> UnregisterPool<T>(this IPoolHub<Type> hub, IObjectPool<T> pool = null) where T : class
            => hub.UnregisterPool(typeof(T), pool);

        public static IObjectPool<T> GetOrCreatePool<T>(this IPoolHub<Type> hub, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => hub.GetOrCreatePool(typeof(T), createPoolFunc);

        public static IObjectPool<T> GetOrCreatePool<T, T2>(this IPoolHub<Type> hub, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => hub.GetOrCreatePool(typeof(T), template, createPoolFunc);

        public static TPool GetOrCreatePool<T, TPool>(this IPoolHub<Type> hub, Func<TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
            => hub.GetOrCreatePool<T, TPool>(typeof(T), createPoolFunc);

        public static TPool GetOrCreatePool<T, T2, TPool>(this IPoolHub<Type> hub, T2 template, Func<T2, TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
            => hub.GetOrCreatePool<T, T2, TPool>(typeof(T), template, createPoolFunc);

        public static T Rent<T>(this IPoolHub<Type> hub, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => hub.Rent(typeof(T), createPoolFunc);

        public static T Rent<T, T2>(this IPoolHub<Type> hub, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => hub.Rent(typeof(T), template, createPoolFunc);

        public static bool Return<T>(this IPoolHub<Type> hub, T obj) where T : class
            => hub.Return(typeof(T), obj);


        public static PooledHandle<T> Rent<T>(this IPoolHub<Type> hub, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => hub.Rent(typeof(T), out obj, createPoolFunc);

        public static PooledHandle<T> Rent<T, T2>(this IPoolHub<Type> hub, out T obj, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => hub.Rent(typeof(T), out obj, template, createPoolFunc);

        public static T RentGeneric<T>(this IPoolHub<Type> hub) where T : class, new()
        {
            return hub.Rent(typeof(T), ObjectPool.CreateGenericFactoryInternal<T>);
        }

        public static PooledHandle<T> RentGeneric<T>(this IPoolHub<Type> hub, out T obj) where T : class, new()
        {
            return hub.Rent(typeof(T), out obj, ObjectPool.CreateGenericFactoryInternal<T>);
        }

        public static List<T> RentList<T>(this IPoolHub<Type> hub)
        {
            return hub.Rent(typeof(List<T>), ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }

        public static PooledHandle<List<T>> RentList<T>(this IPoolHub<Type> hub, out List<T> obj)
        {
            return hub.Rent(typeof(List<T>), out obj, ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }

        public static HashSet<T> RentHashSet<T>(this IPoolHub<Type> hub)
        {
            return hub.Rent(typeof(HashSet<T>), ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }

        public static PooledHandle<HashSet<T>> RentHashSet<T>(this IPoolHub<Type> hub, out HashSet<T> obj)
        {
            return hub.Rent(typeof(HashSet<T>), out obj, ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }

        public static Dictionary<TKey, TValue> RentDictionary<TKey, TValue>(this IPoolHub<Type> hub)
        {
            return hub.Rent(typeof(Dictionary<TKey, TValue>), ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }

        public static PooledHandle<Dictionary<TKey, TValue>> RentDictionary<TKey, TValue>(this IPoolHub<Type> hub, out Dictionary<TKey, TValue> obj)
        {
            return hub.Rent(typeof(Dictionary<TKey, TValue>), out obj, ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }
        #endregion

    }
}