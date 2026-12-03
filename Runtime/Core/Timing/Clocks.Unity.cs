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

        /// <summary>
        /// 一个基于游戏非缩放时间的时钟实例
        /// </summary>
        public static IDeltaClock UnityUnscaleTime => _unityUnscaleTime;
        
        static partial void UpdateOtherClocks(in FrameUpdateEvent ev)
        {
            _unityUnscaleTime.Update(ev.UnscaledTotalTime);
        }
        
        internal static void UpdateFixedClocks(in FrameUpdateEvent ev)
        {
        }
    }
}

#endif