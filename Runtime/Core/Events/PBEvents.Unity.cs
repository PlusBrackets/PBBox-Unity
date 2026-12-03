/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;

namespace PBBox.Core.Events
{
    [AutoStaticsCleanup]
    public static partial class PBEvents
    {
        internal static EventSubject<FrameUpdateEvent> UnityFixedUpdateSubject { get; private set; } = null;
        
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