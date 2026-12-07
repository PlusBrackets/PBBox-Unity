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
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(this IObjectPool<T> pool, out T obj) where T : class
        {
            obj = pool.Rent();
            return new PooledObject(obj, pool);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(this IPoolManager manager, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = manager.GetOrCreatePool<T>(createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(this IPoolManager manager, object key, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = manager.GetOrCreatePool<T>(key, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(this IPoolManager manager, int key, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = manager.GetOrCreatePool<T>(key, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T RentGeneric<T>(this IPoolManager manager) where T : class, new()
        {
            return manager.Rent<T>(ObjectPool.CreateGenericFactoryInternal<T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentGeneric<T>(this IPoolManager manager, out T obj) where T : class, new()
        {
            return manager.Rent<T>(out obj, ObjectPool.CreateGenericFactoryInternal<T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<T> RentList<T>(this IPoolManager manager)
        {
            return manager.Rent<List<T>>(ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentList<T>(this IPoolManager manager, out List<T> obj)
        {
            return manager.Rent<List<T>>(out obj, ObjectPool.CreateCollectionFactoryInternal<List<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HashSet<T> RentHashSet<T>(this IPoolManager manager)
        {
            return manager.Rent<HashSet<T>>(ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentHashSet<T>(this IPoolManager manager, out HashSet<T> obj)
        {
            return manager.Rent<HashSet<T>>(out obj, ObjectPool.CreateCollectionFactoryInternal<HashSet<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Dictionary<TKey, TValue> RentDictionary<TKey, TValue>(this IPoolManager manager)
        {
            return manager.Rent<Dictionary<TKey, TValue>>(ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentDictionary<TKey, TValue>(this IPoolManager manager, out Dictionary<TKey, TValue> obj)
        {
            return manager.Rent<Dictionary<TKey, TValue>>(out obj, ObjectPool.CreateCollectionFactoryInternal<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }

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
    }
}