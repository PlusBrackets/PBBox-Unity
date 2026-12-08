/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Core.Pooling;
using PBBox.Core.Timing;

namespace PBBox
{
    //对象池的一些拓展方法
    public static partial class PBExtensions
    {
        /// <summary>
        /// 设置对象池是否自动清理超时对象
        /// </summary>
        /// <param name="pool"></param>
        /// <param name="enable"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SetAutoClearExpried(this ITimeoutCleanupPool pool, bool enable)
        {
            if (enable)
            {
                ObjectPool.RegisterAutoClearExpried(pool);
            }
            else
            {
                ObjectPool.UnregisterAutoClearExpried(pool);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T>(this IObjectPool<T> pool, out T obj) where T : class
        {
            obj = pool.Rent();
            return new PooledHandle<T>(obj, pool);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T>(this IPoolManager manager, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = manager.GetOrCreatePool<T>(createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<T>(obj, pool);
            }
            obj = null;
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T, T2>(this IPoolManager manager, out T obj, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = manager.GetOrCreatePool(template, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<T>(obj, pool);
            }
            obj = null;
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> Rent<T, TKey>(this IPoolHub<TKey> hub, TKey key, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = hub.GetOrCreatePool<T>(key, createPoolFunc);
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
        public static T RentGeneric<T>(this IPoolManager manager) where T : class, new()
        {
            return manager.Rent(ObjectPool.CreateGenericFactoryInternal<T>);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T RentGeneric<T, TKey>(this IPoolHub<TKey> hub, TKey key) where T : class, new()
        {
            return hub.Rent(key, ObjectPool.CreateGenericFactoryInternal<T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<T> RentGeneric<T>(this IPoolManager manager, out T obj) where T : class, new()
        {
            return manager.Rent(out obj, ObjectPool.CreateGenericFactoryInternal<T>);
        }

        public static PooledHandle<T> RentGeneric<T, TKey>(this IPoolHub<TKey> hub, TKey key, out T obj) where T : class, new()
        {
            return hub.Rent(key, out obj, ObjectPool.CreateGenericFactoryInternal<T>);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<T> RentList<T>(this IPoolManager manager)
        {
            return manager.Rent(ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<T> RentList<T, TKey>(this IPoolHub<TKey> hub, TKey key)
        {
            return hub.Rent(key, ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<List<T>> RentList<T>(this IPoolManager manager, out List<T> obj) 
        {
            return manager.Rent(out obj, ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<List<T>> RentList<T, TKey>(this IPoolHub<TKey> hub, TKey key, out List<T> obj)
        {
            return hub.Rent(key, out obj, ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HashSet<T> RentHashSet<T>(this IPoolManager manager)
        {
            return manager.Rent(ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HashSet<T> RentHashSet<T, TKey>(this IPoolHub<TKey> hub, TKey key)
        {
            return hub.Rent(key, ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<HashSet<T>> RentHashSet<T>(this IPoolManager manager, out HashSet<T> obj)
        {
            return manager.Rent(out obj, ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<HashSet<T>> RentHashSet<T, TKey>(this IPoolHub<TKey> hub, TKey key, out HashSet<T> obj)
        {
            return hub.Rent(key, out obj, ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Dictionary<TKey, TValue> RentDictionary<TKey, TValue>(this IPoolManager manager)
        {
            return manager.Rent(ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Dictionary<TKey, TValue> RentDictionary<TKey, TValue, TKeyHub>(this IPoolHub<TKeyHub> hub, TKeyHub key)
        {
            return hub.Rent(key, ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<Dictionary<TKey, TValue>> RentDictionary<TKey, TValue>(this IPoolManager manager, out Dictionary<TKey, TValue> obj)
        {
            return manager.Rent(out obj, ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledHandle<Dictionary<TKey, TValue>> RentDictionary<TKey, TValue, TKeyHub>(this IPoolHub<TKeyHub> hub, TKeyHub key, out Dictionary<TKey, TValue> obj)
        {
            return hub.Rent(key, out obj, ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }

    }
}