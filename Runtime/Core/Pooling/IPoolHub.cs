/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Pooling
{
    /// <summary>
    /// 对象池合集管理，用于统一管理多个对象池的生命周期和引用计数。调用时如果是热路径，推荐先获取确定实现类型的Pool实例缓存后，再进行操作。
    /// </summary>
    public interface IPoolHub<in TKey>
    {
        bool IsDisposed { get; }
        /// <summary>
        /// 添加对指定键的对象池引用，用于管理该键对应的对象池生命周期, 返回当前引用计数，若对象池不存在则返回-1
        /// </summary>
        int IncrementPoolReferenceCount(TKey key);
        /// <summary>
        /// 减少对指定键的对象池引用计数，用于管理该键对应的对象池生命周期, 返回当前引用计数，若对象池不存在则返回-1
        /// </summary>
        int DecrementPoolReferenceCount(TKey key);
        /// <summary>
        /// 检查指定键的对象池是否存在，返回当前引用计数，若对象池不存在则返回-1
        /// </summary>
        int GetPoolReferenceCount(TKey key);

        /// <summary>
        /// 从外部注册一个对象池
        /// </summary>
        bool RegisterPool(TKey key, IObjectPool pool);
        /// <summary>
        /// 从外部注销一个对象池，如果成功则返回true，否则返回false
        /// </summary>
        /// <param name="pool">要注销的对象池，若为空，则仅根据键进行注销且返回已注销的对象池</param>
        TPool UnregisterPool<TPool>(TKey key, TPool pool = null) where TPool : class, IObjectPool;
        /// <summary>
        /// 获取指定类型对象的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetOrCreatePool<T>(TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 获取指定类型对象的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetOrCreatePool<T, T2>(TKey key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        TPool GetOrCreatePool<T, TPool>(TKey key, Func<TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class;
        /// <summary>
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        TPool GetOrCreatePool<T, T2, TPool>(TKey key, T2 template, Func<T2, TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class;
        /// <summary>
        /// 从对象池中获取一个对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(TKey key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取一个对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T, T2>(TKey key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 将对象返回到对象池中
        /// </summary>aram>
        bool Return<T>(TKey key, T obj) where T : class;
        bool Return(TKey key, object obj);
        /// <summary>
        /// 清理所有对象池，但保留对象池本身
        /// </summary>
        void ClearPools();
        /// <summary>
        /// 释放所有对象池
        /// </summary>
        void DisposePools();
    }
}
