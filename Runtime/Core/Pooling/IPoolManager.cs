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
        /// <remarks>整数键与对象键使用独立的对象池，需要调用对应的重载。</remarks>
        bool RegisterPool<T>(object key, IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 从外部注销一个指定键的对象池，如果对象池存在则返回该对象池，否则返回null
        /// </summary>
        bool UnregisterPool<T>(object key, out IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 注册一个指定整数键的对象池。
        /// </summary>
        bool RegisterPool<T>(int key, IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 注销一个指定整数键的对象池，如果对象池存在则返回该对象池，否则返回null
        /// </summary>
        bool UnregisterPool<T>(int key, out IObjectPool<T> pool) where T : class;
        /// <summary>
        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetPool<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 获取指定键的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetPool<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 获取指定整数键的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        IObjectPool<T> GetPool<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
        /// <summary>
        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
        /// </summary>
        T Rent<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class;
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
        /// 将对象返回到指定整数键的对象池中
        /// </summary>
        bool Return<T>(int key, T obj) where T : class;
        /// <summary>
        /// 清理所有对象池中的对象
        /// </summary>
        void ResetAllPools();
    }

}