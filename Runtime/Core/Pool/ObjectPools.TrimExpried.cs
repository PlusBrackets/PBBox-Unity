using PBBox.Collections;
using PBBox.Pool;

namespace PBBox
{
    public static partial class ObjectPools
    {
        private static readonly IndexedList<IIdleExpiringObjectPool> _autoTrimPools = new IndexedList<IIdleExpiringObjectPool>(false);

        public static bool RegisterAutoTrimExpried(IIdleExpiringObjectPool pool)
        {
            if (pool.IsAutoTrimExpired)
            {
                // 如果对象池已经开启了自动修剪过期对象，则无需再次注册
                return false;
            }
            if (_autoTrimPools.TryAdd(pool))
            {
                pool.IsAutoTrimExpired = true;
                // TODO 从0->1注册更新事件进行查询
                return true;
            }
            Log.Error($"Failed to register auto trim expired pool. A pool for this instance already exists.", "ObjectPools", Log.PBBoxLoggerName);
            return false;
        }

        public static bool UnregisterAutoTrimExpried(IIdleExpiringObjectPool pool)
        {
            if (!pool.IsAutoTrimExpired)
            {
                // 如果对象池未开启自动修剪过期对象，则无需注销
                return false;
            }
            if (_autoTrimPools.TryRemove(pool))
            {
                pool.IsAutoTrimExpired = false;
                // TODO 从1->0注销更新事件进行查询
                return true;
            }
            return false;
        }

        /// <summary>
        /// 修剪所有过期的对象池中的对象。
        /// </summary>
        /// <param name="maxDestroyCount"></param>
        /// <param name="perPoolMaxDestroyCount"></param>
        /// <returns></returns>
        public static int TrimAllExpired(int maxDestroyCount = 0, int perPoolMaxDestroyCount = 0)
        {
            int totalDestroyed = 0;
            maxDestroyCount = maxDestroyCount <= 0 ? int.MaxValue : maxDestroyCount;
            foreach (var pool in _autoTrimPools)
            {
                totalDestroyed += pool.TrimExpired(perPoolMaxDestroyCount);
                if (totalDestroyed >= maxDestroyCount)
                {
                    break;
                }
            }
            return totalDestroyed;
        }

    }
}