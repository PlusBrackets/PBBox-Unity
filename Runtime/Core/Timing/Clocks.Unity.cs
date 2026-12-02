/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using UnityEngine;
using PBBox.Core.Events;

namespace PBBox.Core.Timing
{
    public static partial class Clocks
    {
        private static Clock _unityUnscaleTime = new Clock();

        /// <summary>
        /// 一个基于游戏非缩放时间的时钟实例
        /// </summary>
        public static IDeltaClock UnityUnscaleTime => _unityUnscaleTime;
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitUnity()
        {
            GlobalEvents.OnFrameUpdate.Subscribe(OnFrameUpdate, -100);
            GlobalEvents.OnUnityFixedUpdate.Subscribe(OnFixedUpdate, -100);
        }

        private static void OnFrameUpdate(in FrameUpdateEvent ev)
        {
            _gameTime.Update(ev.TotalTime);
            UpdateCachedClocks();
        }
        
        private static void OnFixedUpdate(in FrameUpdateEvent ev)
        {
            _unityUnscaleTime.Update(ev.TotalTime);
        }
    }
}

#endif