/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;

namespace PBBox.Core.Events
{
    [AutoStaticsCleanup]
    public static partial class GlobalEvents
    {
        internal static EventSubject<FrameUpdateEvent> UnityLateUpdateSubject { get; private set; } = null;
        internal static EventSubject<FrameUpdateEvent> UnityFixedUpdateSubject { get; private set; } = null;
        
        /// <summary>
        /// Unity的LateUpdate事件
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnUnityLateUpdate
        {
            get
            {
                if (UnityLateUpdateSubject == null)
                {
                    UnityLateUpdateSubject = new EventSubject<FrameUpdateEvent>();
                }
                return UnityLateUpdateSubject;
            }
        }

        /// <summary>
        /// Unity的FixedUpdate事件
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnUnityFixedUpdate
        {
            get
            {
                if (UnityFixedUpdateSubject == null)
                {
                    UnityFixedUpdateSubject = new EventSubject<FrameUpdateEvent>();
                }
                return UnityFixedUpdateSubject;
            }
        }
    }
}
#endif