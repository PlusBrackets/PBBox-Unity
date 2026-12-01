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
    public interface IPoolManager : ISingleton<IPoolManager>
    {
        /// <summary>
        /// 从外部注册一个对象池
        /// </summary>
        bool RegisterPool<T>(IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 从外部注销一个对象池，如果对象池存在则返回该对象池，否者返回null
        /// </summary>
        bool UnregisterPool<T>(out IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 从外部注册一个指定键的对象池
        /// </summary>
        bool RegisterPool<T>(object key, IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 从外部注销一个指定键的对象池，如果对象池存在则返回该对象池，否则返回null
        /// </summary>
        bool UnregisterPool<T>(object key, out IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetPool<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 获取指定键的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetPool<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 将对象返回到对象池中
        /// </summary>
        bool Return<T>(T obj) where T : class;
        /// <summary>
        /// 将对象返回到对象池中
        /// </summary>aram>
        /// <returns></returns>
        bool Return<T>(object key, T obj) where T : class;
        /// <summary>
        /// 清理所有对象池中的对象
        /// </summary>
        void ResetAllPools();
    }

    public static partial class PBExtensions
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T RentGeneric<T>(this IPoolManager manager) where T : class, new()
        {
            return manager.Rent<T>(ObjectPoolHelper.CreateGenericPool<T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentGeneric<T>(this IPoolManager manager, out T obj) where T : class, new()
        {
            return manager.Rent<T>(out obj, ObjectPoolHelper.CreateGenericPool<T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<T> RentList<T>(this IPoolManager manager)
        {
            return manager.Rent<List<T>>(ObjectPoolHelper.CreateCollectionPool<List<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentList<T>(this IPoolManager manager, out List<T> obj)
        {
            return manager.Rent<List<T>>(out obj, ObjectPoolHelper.CreateCollectionPool<List<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HashSet<T> RentHashSet<T>(this IPoolManager manager)
        {
            return manager.Rent<HashSet<T>>(ObjectPoolHelper.CreateCollectionPool<HashSet<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentHashSet<T>(this IPoolManager manager, out HashSet<T> obj)
        {
            return manager.Rent<HashSet<T>>(out obj, ObjectPoolHelper.CreateCollectionPool<HashSet<T>, T>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Dictionary<TKey, TValue> RentDictionary<TKey, TValue>(this IPoolManager manager)
        {
            return manager.Rent<Dictionary<TKey, TValue>>(ObjectPoolHelper.CreateCollectionPool<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject RentDictionary<TKey, TValue>(this IPoolManager manager, out Dictionary<TKey, TValue> obj)
        {
            return manager.Rent<Dictionary<TKey, TValue>>(out obj, ObjectPoolHelper.CreateCollectionPool<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>);
        }
    }
}