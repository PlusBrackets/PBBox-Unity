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
    public static partial class Schedule
    {
        private static Scheduler _unityUnscaleTime = new Scheduler(Clocks.GameUnscaleTime);
        private static Scheduler _unityFixedTime = new Scheduler(Clocks.FixedTime, 32, 12);
        private static Scheduler _unityFixedUnscaleTime = new Scheduler(Clocks.FixedUnscaleTime, 32, 12);

        public static Scheduler GameUnscaleTime => _unityUnscaleTime;
        public static Scheduler FixedTime => _unityFixedTime;
        public static Scheduler FixedUnscaleTime => _unityFixedUnscaleTime;

        internal static EventSubject<FrameUpdateEvent> OnFixedUpdateInternal = new EventSubject<FrameUpdateEvent>();

        /// <summary>
        /// Unity的FixedUpdate事件
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnFrameFixedUpdate => OnFixedUpdateInternal;

        internal static void TickFixedUpdate(in FrameUpdateEvent ev)
        {
            _unityFixedTime.Tick();
            _unityFixedUnscaleTime.Tick();
            OnFixedUpdateInternal?.Publish(in ev);
        }

        static partial void TickOtherSchedule()
        {
            _unityUnscaleTime.Tick();
        }
    }
}
#endif