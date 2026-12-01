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
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public static partial class ObjectPoolHelper
    {
        // 自动修剪过期对象时轮询所有注册的对象池一圈的最小时间间隔
        private const float AUTO_TRIM_ROUND_INTERVAL = 300f;

        private static IndexedList<IIdleExpiringObjectPool> _autoTrimPools = new IndexedList<IIdleExpiringObjectPool>(keepOrderly: false);
        private static double _lastAutoTrimTime = 0;
        private static int _autoTrimPoolIndex = 0;
        private static EventSubscription _updateSubscription;

        public static float DefaultIdleTimeout { get; set; } = 600f;
        public static float? DefaultTrimMaxDestroyRatio { get; set; } = 0.3f;

        /// <summary>
        /// 注册一个对象池以启用自动修剪过期对象。
        /// </summary>
        /// <param name="pool"></param>
        /// <returns></returns>
        public static bool RegisterAutoTrimExpried(IIdleExpiringObjectPool pool)
        {
            if (pool.IsRegisterAutoTrimExpired)
            {
                // 如果对象池已经开启了自动修剪过期对象，则无需再次注册
                return false;
            }
            if (_autoTrimPools.TryAdd(pool))
            {
                pool.IsRegisterAutoTrimExpired = true;
                if (!_updateSubscription.IsValid)
                {
                    _lastAutoTrimTime = 0;
                    _autoTrimPoolIndex = 0;
#if UNITY_5_3_OR_NEWER
                    _updateSubscription = GlobalEvents.OnUnityLateUpdate.Subscribe(Update, 100);
#else
                    _updateSubscription = PBEvents.OnFrameUpdate.Subscribe(Update, 100);
#endif
                }
                return true;
            }
            Log.Error($"Failed to register auto trim expired pool. A pool for this instance already exists.", "ObjectPools", Log.PBBoxLoggerName);
            return false;
        }

        /// <summary>
        /// 注销一个对象池以停止自动修剪过期对象。
        /// </summary>
        /// <param name="pool"></param>
        /// <returns></returns>
        public static bool UnregisterAutoTrimExpried(IIdleExpiringObjectPool pool)
        {
            if (!pool.IsRegisterAutoTrimExpired)
            {
                // 如果对象池未开启自动修剪过期对象，则无需注销
                return false;
            }
            if (_autoTrimPools.TryRemove(pool))
            {
                pool.IsRegisterAutoTrimExpired = false;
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
            float interval = AUTO_TRIM_ROUND_INTERVAL / poolCount;
            double now = Clocks.StopwatchCached.Now;
            if (now - _lastAutoTrimTime < interval)
            {
                return;
            }
            _lastAutoTrimTime = now;
            var rawList = _autoTrimPools.RawItems;
            int rawCount = rawList.Count;
            _autoTrimPoolIndex = (_autoTrimPoolIndex + 1) % rawCount;
            for (int i = _autoTrimPoolIndex; i < rawCount; i++)
            {
                var pool = rawList[i];
                if (pool != null)
                {
                    int maxDestroyCount = pool.TrimMaxDestroyCount;
                    int destroyed = pool.TrimExpired(maxDestroyCount);
                    _autoTrimPoolIndex = i;
                    // 每次Tick只修剪一个对象池
                    break;
                }
            }
        }

        /// <summary>
        /// 修剪所有过期的对象池中的对象。
        /// </summary>
        /// <param name="maxDestroyCount"></param>
        /// <param name="perPoolMaxDestroyCount"></param>
        /// <returns></returns>
        public static int TrimAllExpired(int maxDestroyCount = 0)
        {
            int totalDestroyed = 0;
            maxDestroyCount = maxDestroyCount <= 0 ? int.MaxValue : maxDestroyCount;
            foreach (var pool in _autoTrimPools)
            {
                totalDestroyed += pool.TrimExpired(pool.TrimMaxDestroyCount);
                if (totalDestroyed >= maxDestroyCount)
                {
                    break;
                }
            }
            return totalDestroyed;
        }

        internal static ObjectPool<T> CreateGenericPool<T>() where T : class, new()
        {
            return new ObjectPool<T>(() => new T(), onDestroy: obj => (obj as IDisposable)?.Dispose())
                .SetTrimExpiredParam(DefaultIdleTimeout)
                .SetTrimMaxDestroyRatio(DefaultTrimMaxDestroyRatio)
                .SetAutoTrimExpried(true);
        }
        internal static ObjectPool<T> CreateCollectionPool<T, TItem>() where T : class, ICollection<TItem>, new()
        {
            return new ObjectPool<T>(() => new T(), onReturn: obj => obj.Clear())
                .SetTrimExpiredParam(DefaultIdleTimeout)
                .SetTrimMaxDestroyRatio(DefaultTrimMaxDestroyRatio)
                .SetAutoTrimExpried(true);
        }
    }
}