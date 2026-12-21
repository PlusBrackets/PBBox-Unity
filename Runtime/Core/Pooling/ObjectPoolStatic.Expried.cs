/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using PBBox.Core.Collections;
using PBBox.Core.Events;
using PBBox.Core.Timing;

namespace PBBox.Core.Pooling
{
    public static partial class ObjectPool
    {
        private static IndexedList<ITimeoutCleanupPool> _autoTrimPools = new IndexedList<ITimeoutCleanupPool>(keepOrderly: false);
        private static double _lastAutoCleanupTime = 0;
        private static int _autoCleanupPoolIndex = 0;
        private static EventSubscription _updateSubscription;

        /// <summary>
        /// 自动修剪过期对象时轮询所有注册的对象池一圈的最小时间间隔
        /// </summary>
        public static float AutoClearRoundMinInterval { get; set; } = 300f;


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
            if (_autoTrimPools.Remove(pool))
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
    }
}
