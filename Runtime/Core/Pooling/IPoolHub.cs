/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Pooling
{
    public interface IPoolHub<TKey>
    {
        /// <summary>
        /// 从外部注册一个对象池
        /// </summary>
        bool RegisterPool<T>(TKey key, IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 从外部注销一个对象池，如果对象池存在则返回该对象池，否者返回null
        /// </summary>
        bool UnregisterPool<T>(TKey key, out IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetOrCreatePool<T>(TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetOrCreatePool<T>(TKey key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取一个对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取一个对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(TKey key, T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 将对象返回到对象池中
        /// </summary>aram>
        bool Return<T>(TKey key, T obj) where T : class;
        /// <summary>
        /// 清理所有对象池，但保留对象池本身
        /// </summary>
        void ClearPools();
        /// <summary>
        /// 清理指定键的对象池
        /// </summary>
        void ClearPool(TKey key);
        /// <summary>
        /// 释放所有对象池
        /// </summary>
        void DisposePools();
    }
}