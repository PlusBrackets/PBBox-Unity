/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using PBBox.Core.AssetManagement;
using PBBox.Core.Timing;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{
    [Serializable]
    public struct GameObjectPoolParams
    {
        public static readonly GameObjectPoolParams Default = new GameObjectPoolParams
        {
            IsActiveObjOnRent = true,
            IsUnactiveObjOnReturn = true,
            IsTrackActiveItemDestroy = false,
            IsDestroyActiveItemsOnPoolDispose = true,
            IsRecycleOldestWhenFull = false,
            InternalParams = new ObjectPoolParams
            {
                InitialCapacity = 10,
                MaxSize = 1000,
                IdleTimeoutSec = 600f,
                ClockType = Clocks.ClockType.Default,
                ExpriedMaxDestroyRatio = 0.3f,
                ExpriedMaxDestroyCount = 60,
                IsAutoClearExpried = false,
            }
        };
        
        [Tooltip("是否在租用对象时激活GameObject")]
        public bool IsActiveObjOnRent;
        [Tooltip("是否在归还对象时将GameObject设为非激活状态")]
        public bool IsUnactiveObjOnReturn;
        /// <summary>
        /// 是否跟踪活动项的销毁，若为true，则在活动中的GameObject被销毁时也会销毁对应的池项
        /// </summary>
        [Tooltip("是否跟踪活动项的销毁，若为true，则在活动中的GameObject被销毁时也会销毁对应的池项")]
        public bool IsTrackActiveItemDestroy;
        [Tooltip("是否在池释放时销毁所有活动的GameObject")]
        public bool IsDestroyActiveItemsOnPoolDispose;
        /// <summary>
        /// <para>当活跃借出数量达到 MaxSize 时，是否回收最早借出的实例再重新借出，需注意脚本引用该实例的使用方式</para>
        /// <para>MaxSize 不是严格的活跃对象上限，并发异步租用可能超过该值，调用方需自行控制</para>
        /// </summary>
        [Tooltip("当活跃借出数量达到 MaxSize 时，Rent 会强制回收最早借出的实例再重新借出，需注意脚本引用该实例的使用方式" +
        "\nMaxSize不是严格的活跃对象上限，并发异步租用可能超过该值，调用方需自行控制")]
        public bool IsRecycleOldestWhenFull;

        public ObjectPoolParams InternalParams;

        public GameObjectPoolParams(GameObjectPoolParams other)
        {
            IsActiveObjOnRent = other.IsActiveObjOnRent;
            IsUnactiveObjOnReturn = other.IsUnactiveObjOnReturn;
            IsTrackActiveItemDestroy = other.IsTrackActiveItemDestroy;
            IsDestroyActiveItemsOnPoolDispose = other.IsDestroyActiveItemsOnPoolDispose;
            IsRecycleOldestWhenFull = other.IsRecycleOldestWhenFull;
            InternalParams = other.InternalParams;
        }
    }
}
#endif