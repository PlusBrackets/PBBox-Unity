/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using PBBox.Core.Events;
using Unity.Scripting.LifecycleManagement;

namespace PBBox.Core.Timing
{
    [AutoStaticsCleanup]
    public static partial class Clocks
    {
        private static Clock _unityUnscaleTime = new Clock();
        private static Clock _unityFixedTime = new Clock();
        private static Clock _unityFixedUnscaleTime = new Clock();

        /// <summary>
        /// 一个基于游戏非缩放时间的时钟实例
        /// </summary>
        public static IDeltaClock GameUnscaleTime => _unityUnscaleTime;
        /// <summary>
        /// 一个基于游戏固定时间的时钟实例
        /// </summary>
        public static IDeltaClock FixedTime => _unityFixedTime;
        /// <summary>
        /// 一个基于游戏固定非缩放时间的时钟实例
        /// </summary>
        public static IDeltaClock FixedUnscaleTime => _unityFixedUnscaleTime;
        
        static partial void InitializeOtherClocks(in FrameUpdateEvent ev)
        {
            UpdateOtherClocks(ev);
        }

        static partial void UpdateOtherClocks(in FrameUpdateEvent ev)
        {
            _unityUnscaleTime.Update(ev.UnscaledTotalTime);
        }
        
        internal static void FixedUpdate(in FrameUpdateEvent ev)
        {
            _unityFixedTime.Update(ev.TotalTime);
            _unityFixedUnscaleTime.Update(ev.UnscaledTotalTime);
        }
    }
}

#endif