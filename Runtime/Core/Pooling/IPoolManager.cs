/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Threading.Tasks;
using PBBox.Core.Singletons;

namespace PBBox.Core.Pooling
{
    public interface IPoolManager : ISingleton<IPoolManager>, IPoolHub<object>, IPoolHub<int>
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
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetOrCreatePool<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetOrCreatePool<T>(T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(T template, Func<T, IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 将对象返回到对象池中
        /// </summary>
        bool Return<T>(T obj) where T : class;
        /// <summary>
        /// 清理指定键的对象池
        /// </summary>
        void ClearPool<T>() where T : class;
    }

}