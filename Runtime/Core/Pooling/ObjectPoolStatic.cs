/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using PBBox.Core.Collections;
using PBBox.Core.Events;
using PBBox.Core.Timing;
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PBBox.Core.Pooling
{
    /// <summary>
    /// 对象池辅助类，提供对象池的自动修剪和工厂方法。
    /// </summary>
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public static partial class ObjectPool
    {
        /// <summary>
        /// 通过IPoolManager拓展方法创建的默认的对象池参数。
        /// </summary>
        public static ObjectPoolParams DefaultPoolParams { get; set; } = new ObjectPoolParams
        {
            InitialCapacity = 10,
            MaxSize = 10000,
            IdleTimeoutSec = 600f,
            ClockType = Clocks.ClockType.Default,
            ExpriedMaxDestroyRatio = 0.3f,
            ExpriedMaxDestroyCount = int.MaxValue,
            IsAutoClearExpried = true,
        };
        
        public static ObjectPoolHub<object> Global { get; } = new ObjectPoolHub<object>();

        internal static ObjectPool<T> CreateGenericFactoryInternal<T>() where T : class, new()
        {
            return CreateGeneric<T>(DefaultPoolParams);
        }
        
        internal static ObjectPool<T> CreateCollectionFactoryInternal<T, TItem>() where T : class, ICollection<TItem>, new()
        {
            return CreateCollection<T, TItem>(DefaultPoolParams);
        }

        /// <summary>
        /// 创建一个通用对象池实例。新建对象使用new T()，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<T> CreateGeneric<T>(Action<T> onRent = null, Action<T> onReturn = null, int initialCapacity = 10, int maxSize = 10000) where T : class, new()
        {
            return new ObjectPool<T>(
                createFunc: static () => new T(),
                onRent: onRent,
                onReturn: onReturn,
                onDestroy: static obj => (obj as IDisposable)?.Dispose(),
                initialCapacity,
                maxSize);
        }

        /// <summary>
        /// 创建一个通用对象池实例。新建对象使用new T()，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<T> CreateGeneric<T>(ObjectPoolParams param, Action<T> onRent = null, Action<T> onReturn = null) where T : class, new()
        {
            return new ObjectPool<T>(
                createFunc: static () => new T(),
                poolParams: param,
                onRent: onRent,
                onReturn: onReturn,
                onDestroy: obj => (obj as IDisposable)?.Dispose());
        }

        /// <summary>
        /// 创建一个集合对象池实例。新建对象使用new T()，归还对象时会调用Clear()方法清空集合，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<T> CreateCollection<T, TItem>(int initialCapacity = 10, int maxSize = 10000) where T : class, ICollection<TItem>, new()
        {
            return CreateGeneric<T>(
                onRent: null,
                onReturn: static obj => obj.Clear(),
                initialCapacity: initialCapacity,
                maxSize: maxSize);
        }

        /// <summary>
        /// 创建一个集合对象池实例。新建对象使用new T()，归还对象时会调用Clear()方法清空集合，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<T> CreateCollection<T, TItem>(ObjectPoolParams param) where T : class, ICollection<TItem>, new()
        {
            return CreateGeneric<T>(
                param,
                onRent: null,
                onReturn: static obj => obj.Clear());
        }

        /// <summary>
        /// 创建一个List对象池实例。新建对象使用new List<T>()，归还对象时会调用Clear()方法清空列表，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<List<T>> CreateList<T>(int initialCapacity = 10, int maxSize = 10000)
        {
            return CreateCollection<List<T>, T>(initialCapacity, maxSize);
        }

        /// <summary>
        /// 创建一个List对象池实例。新建对象使用new List<T>()，归还对象时会调用Clear()方法清空列表，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。。
        /// </summary>
        public static ObjectPool<List<T>> CreateList<T>(ObjectPoolParams param)
        {
            return CreateCollection<List<T>, T>(param);
        }

        /// <summary>
        /// 创建一个HashSet对象池实例。新建对象使用new HashSet<T>()，归还对象时会调用Clear()方法清空集合，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<HashSet<T>> CreateHashSet<T>(int initialCapacity = 10, int maxSize = 10000)
        {
            return CreateCollection<HashSet<T>, T>(initialCapacity, maxSize);
        }

        /// <summary>
        /// 创建一个HashSet对象池实例。新建对象使用new HashSet<T>()，归还对象时会调用Clear()方法清空集合，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<HashSet<T>> CreateHashSet<T>(ObjectPoolParams param)
        {
            return CreateCollection<HashSet<T>, T>(param);
        }

        /// <summary>
        /// 创建一个Dictionary对象池实例。新建对象使用new Dictionary<TKey, TValue>()，归还对象时会调用Clear()方法清空字典，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。
        /// </summary>
        public static ObjectPool<Dictionary<TKey, TValue>> CreateDictionary<TKey, TValue>(int initialCapacity = 10, int maxSize = 10000)
        {
            return CreateCollection<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>(initialCapacity, maxSize);
        }

        /// <summary>
        /// 创建一个Dictionary对象池实例。新建对象使用new Dictionary<TKey, TValue>()，归还对象时会调用Clear()方法清空字典，销毁对象时会调用IDisposable.Dispose()（如果对象实现了IDisposable）。。
        /// </summary>
        public static ObjectPool<Dictionary<TKey, TValue>> CreateDictionary<TKey, TValue>(ObjectPoolParams param)
        {
            return CreateCollection<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>(param);
        }

    }
}