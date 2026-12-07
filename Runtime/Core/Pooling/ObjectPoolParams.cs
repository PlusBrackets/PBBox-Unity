/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using PBBox.Core.Timing;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#endif

namespace PBBox.Core.Pooling
{
    [Serializable]
    public struct ObjectPoolParams
    {
        public static readonly ObjectPoolParams Default = new ObjectPoolParams
        {
            InitialCapacity = 10,
            MaxSize = 10000,
            IdleTimeoutSec = 600f,
            ClockType = Clocks.ClockType.Default,
            ExpriedMaxDestroyRatio = -1f,
            ExpriedMaxDestroyCount = int.MaxValue,
            IsAutoClearExpried = false,
        };

        /// <summary>
        /// 对象池队列的初始容量
        /// </summary>
#if UNITY_5_3_OR_NEWER
        [Tooltip("对象池队列的初始容量")]
#endif
        public int InitialCapacity;
        
        /// <summary>
        /// 对象池队列的最大容量
        /// </summary>
#if UNITY_5_3_OR_NEWER
        [Tooltip("对象池队列的最大容量")]
#endif
        public int MaxSize;
        
        /// <summary>
        /// 空闲对象的超时时间，单位为秒
        /// </summary>
#if UNITY_5_3_OR_NEWER
        [Tooltip("空闲对象的超时时间，单位为秒")]
#endif
        public float IdleTimeoutSec;

        /// <summary>
        /// 使用的时钟类型
        /// </summary>
#if UNITY_5_3_OR_NEWER
        [Tooltip("使用的时钟类型")]
#endif
        public Clocks.ClockType ClockType;

        /// <summary>
        /// 每次修剪时最大销毁对象比例，设置为小于等于0表示不使用比例，实际不超过最大销毁数量
        /// </summary>
#if UNITY_5_3_OR_NEWER
        [Tooltip("每次修剪时最大销毁对象比例，优先于固定数量，设置为小于等于0表示不使用比例")]
#endif
        public float ExpriedMaxDestroyRatio;

        /// <summary>
        /// 每次修剪时最大销毁对象数量
        /// </summary>
#if UNITY_5_3_OR_NEWER
        [Tooltip("每次修剪时最大销毁对象数量")]
#endif
        public int ExpriedMaxDestroyCount;
        
        /// <summary>
        /// 是否自动清理超时对象
        /// </summary>
#if UNITY_5_3_OR_NEWER
        [Tooltip("是否自动清理超时对象")]
#endif
        public bool IsAutoClearExpried;
        
        
        public ObjectPoolParams(ObjectPoolParams other)
        {
            InitialCapacity = other.InitialCapacity;
            MaxSize = other.MaxSize;
            IdleTimeoutSec = other.IdleTimeoutSec;
            ClockType = other.ClockType;
            ExpriedMaxDestroyRatio = other.ExpriedMaxDestroyRatio;
            ExpriedMaxDestroyCount = other.ExpriedMaxDestroyCount;
            IsAutoClearExpried = other.IsAutoClearExpried;
        }
    }
}