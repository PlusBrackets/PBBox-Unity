///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//using System;
//using System.Runtime.CompilerServices;
//using System.Threading.Tasks;
//using PBBox.Core.Pooling;
//using PBBox.Core.Singletons;
//
//namespace PBBox.Core.Pooling
//{
//    /// <summary>
//    /// <para>对象池管理器接口，提供对象池的注册、注销、获取和对象租用等功能</para>
//    /// <para>默认支持type类型的键值，也支持通过对象类型或整数键管理对象池</para>
//    /// </summary>
//    public interface IPoolManager : ISingleton<IPoolManager>, IPoolHub<object>, IPoolHub<int>, IPoolHub<Type>
//    {
//    }
//
//}
//
//namespace PBBox
//{
//    public static partial class PBExtensions
//    {
//        /// <summary>
//        /// 添加对指定键的对象池引用，用于管理该键对应的对象池生命周期
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static void IncrementPoolReferenceCount<T>(this IPoolManager manager) => manager.IncrementPoolReferenceCount(typeof(T));
//        /// <summary>
//        /// 减少对指定键的对象池引用计数，用于管理该键对应的对象池生命周期
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static void DecrementPoolReferenceCount<T>(this IPoolManager manager) => manager.DecrementPoolReferenceCount(typeof(T));
//        /// <summary>
//        /// 检查指定键的对象池是否存在，返回当前引用计数，若对象池不存在则返回-1
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static int ContainsPool<T>(this IPoolManager manager) => manager.GetPoolReferenceCount(typeof(T));
//        /// <summary>
//        /// 从外部注册一个对象池
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static bool RegisterPool<T>(this IPoolManager manager, IObjectPool<T> pool) where T : class => manager.RegisterPool(typeof(T), pool);
//        /// <summary>
//        /// 从外部注销一个对象池，如果成功则返回true，否则返回false
//        /// </summary>
//        /// <param name="pool">要注销的对象池，若为空，则仅根据键进行注销且返回已注销的对象池</param>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static IObjectPool<T> UnregisterPool<T>(this IPoolManager manager, IObjectPool<T> pool = null) where T : class
//            => manager.UnregisterPool(typeof(T), pool);
//        /// <summary>
//        /// 获取指定类型对象的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static IObjectPool<T> GetOrCreatePool<T>(this IPoolManager manager, Func<IObjectPool<T>> createPoolFunc = null) where T : class
//            => manager.GetOrCreatePool(typeof(T), createPoolFunc);
//        /// <summary>
//        /// 获取指定类型的对象对象池，如果对象池不存在则使用指定的工厂方法创建对象池
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static IObjectPool<T> GetOrCreatePool<T, T2>(this IPoolManager manager, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
//            => manager.GetOrCreatePool(typeof(T), template, createPoolFunc);
//        /// <summary>
//        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static TPool GetOrCreatePool<T, TPool>(this IPoolManager manager, Func<TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//            => manager.GetOrCreatePool<T, TPool>(typeof(T), createPoolFunc);
//        /// <summary>
//        /// 获取指定类型的对象池，如果对象池不存在则使用指定的工厂方法创建对象池
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static TPool GetOrCreatePool<T, T2, TPool>(this IPoolManager manager, T2 template, Func<T2, TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//            => manager.GetOrCreatePool<T, T2, TPool>(typeof(T), template, createPoolFunc);
//        /// <summary>
//        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static T Rent<T>(this IPoolManager manager, Func<IObjectPool<T>> createPoolFunc = null) where T : class
//            => manager.Rent(typeof(T), createPoolFunc);
//        /// <summary>
//        /// 从对象池中获取对象，如果对象池不存在则使用指定的工厂方法创建对象池
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static T Rent<T, T2>(this IPoolManager manager, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
//            => manager.Rent(typeof(T), template, createPoolFunc);
//        /// <summary>
//        /// 将对象返回到对象池中
//        /// </summary>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public static bool Return<T>(this IPoolManager manager, T obj) where T : class
//            => manager.Return(typeof(T), obj);
//    }
//}