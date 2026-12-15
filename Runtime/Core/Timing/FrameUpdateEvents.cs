/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using PBBox.Core.Events;
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PBBox.Core.Timing
{
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
    #endif
    public static class FrameUpdateEvents
    {
        internal static EventSubject<FrameUpdateEvent> OnUpdateInternal = new EventSubject<FrameUpdateEvent>();
        internal static EventSubject<FrameUpdateEvent> OnLateUpdateInternal = new EventSubject<FrameUpdateEvent>();
        
        /// <summary>
        /// 帧更新事件
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnUpdate => OnUpdateInternal;

        /// <summary>
        /// LateUpdate事件，在帧更新事件之后触发
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnLateUpdate => OnLateUpdateInternal;

        internal static void Update(in FrameUpdateEvent ev)
        {
            OnUpdateInternal.Publish(in ev);
        }

        internal static void LateUpdate(in FrameUpdateEvent ev)
        {
            OnLateUpdateInternal.Publish(in ev);
        }

#if UNITY_5_3_OR_NEWER
        internal static EventSubject<FrameUpdateEvent> OnFixedUpdateInternal = new EventSubject<FrameUpdateEvent>();
        /// <summary>
        /// Unity的FixedUpdate事件
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnFixedUpdate => OnFixedUpdateInternal;

        internal static void FixedUpdate(in FrameUpdateEvent ev)
        {
            OnFixedUpdateInternal.Publish(in ev);
        }
#endif
    }
}