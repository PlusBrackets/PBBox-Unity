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
        private static IndexedList<ITimeoutCleanupPool> _autoTrimPools = new IndexedList<ITimeoutCleanupPool>(keepOrderly: false);
        private static double _lastAutoCleanupTime = 0;
        private static int _autoCleanupPoolIndex = 0;
        private static EventSubscription _updateSubscription;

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
        /// <summary>
        /// 自动修剪过期对象时轮询所有注册的对象池一圈的最小时间间隔
        /// </summary>
        public static float AutoClearRoundMinInterval { get; set; } = 300f;

        #region Auto Clear Expired Pools

        /// <summary>
        /// 注册一个对象池以启用自动修剪过期对象。
        /// </summary>
        public static bool RegisterAutoClearExpried(ITimeoutCleanupPool pool)
        {
            if (pool.IsRegisteredAutoClearn)
            {
                // 如果对象池已经开启了自动修剪过期对象，则无需再次注册
                return false;
            }
            if (_autoTrimPools.TryAdd(pool))
            {
                pool.IsRegisteredAutoClearn = true;
                if (!_updateSubscription.IsValid)
                {
                    _lastAutoCleanupTime = 0;
                    _autoCleanupPoolIndex = 0;
                    _updateSubscription = FrameUpdateEvents.OnLateUpdateInternal.Subscribe(Update, 100);
                }
                return true;
            }
            Log.Error($"Failed to register auto trim expired pool. A pool for this instance already exists.", "ObjectPools", Log.PBBoxLoggerName);
            return false;
        }

        /// <summary>
        /// 注销一个对象池以停止自动修剪过期对象。
        /// </summary>
        public static bool UnregisterAutoClearExpried(ITimeoutCleanupPool pool)
        {
            if (!pool.IsRegisteredAutoClearn)
            {
                // 如果对象池未开启自动修剪过期对象，则无需注销
                return false;
            }
            if (_autoTrimPools.TryRemove(pool))
            {
                pool.IsRegisteredAutoClearn = false;
                if (_autoTrimPools.Count == 0)
                {
                    _updateSubscription.Dispose();
                }
                return true;
            }
            return false;
        }

        private static void Update(in FrameUpdateEvent ev)
        {
            int poolCount = _autoTrimPools.Count;
            if (poolCount == 0)
            {
                return;
            }
            // 计算下一个需要修剪的池的间隔
            float interval = AutoClearRoundMinInterval / poolCount;
            double now = Clocks.StopwatchCached.Now;
            if (now - _lastAutoCleanupTime < interval)
            {
                return;
            }
            _lastAutoCleanupTime = now;
            var rawList = _autoTrimPools.RawItems;
            int rawCount = rawList.Count;
            _autoCleanupPoolIndex = (_autoCleanupPoolIndex + 1) % rawCount;
            for (int i = _autoCleanupPoolIndex; i < rawCount; i++)
            {
                var pool = rawList[i];
                if (pool != null)
                {
                    //int maxDestroyCount = pool.ClearExpiredMaxDestroyCount;
                    pool.ClearExpired();
                    _autoCleanupPoolIndex = i;
                    // 每次Tick只修剪一个对象池
                    break;
                }
            }
        }

        /// <summary>
        /// 修剪所有过期的对象池中的对象。
        /// </summary>
        /// <param name="maxDestroyCount">总共可清理的最大数量, 小于等于0表示不限制</param>
        public static int ClearAllExpired(int maxDestroyCount = 0)
        {
            int totalDestroyed = 0;
            if (maxDestroyCount <= 0 || maxDestroyCount == int.MaxValue)
            {

                foreach (var pool in _autoTrimPools)
                {
                    totalDestroyed += pool.ClearExpired();
                }
            }
            else
            {
                foreach (var pool in _autoTrimPools)
                {
                    totalDestroyed += pool.ClearExpired(maxDestroyCount - totalDestroyed);
                    if (totalDestroyed >= maxDestroyCount)
                    {
                        break;
                    }
                }
            }
            return totalDestroyed;
        }

        public static int CaculateExpriedMaxAllowedDestroyCount(int poolCount, float? expriedMaxDestroyRatio, int expriedMaxDestroyCount, int maxDestroyCount)
        {
            var maxAllowedDestroyCount = expriedMaxDestroyRatio.HasValue ? (int)Math.Min(Math.Max(expriedMaxDestroyRatio.Value * poolCount, 1), expriedMaxDestroyCount) : expriedMaxDestroyCount;
            return Math.Min(maxAllowedDestroyCount, maxDestroyCount <= 0 ? int.MaxValue : maxDestroyCount);
        }

        #endregion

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
                createFunc: () => new T(),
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