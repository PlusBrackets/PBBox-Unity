/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER

#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PBBox.Core.Timing
{
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public static partial class Schedule
    {
        private static Scheduler _unityUnscaleTime = new Scheduler(Clocks.GameUnscaleTime);
        private static Scheduler _unityFixedTime = new Scheduler(Clocks.FixedTime, 32, 12);
        private static Scheduler _unityFixedUnscaleTime = new Scheduler(Clocks.FixedUnscaleTime, 32, 12);

        public static Scheduler GameUnscaleTime => _unityUnscaleTime;
        public static Scheduler FixedTime => _unityFixedTime;
        public static Scheduler FixedUnscaleTime => _unityFixedUnscaleTime;

        internal static void TickOtherStatics()
        {
            _unityUnscaleTime.Tick();
        }

        internal static void TickFixedUpdateStatics()
        {
            _unityFixedTime.Tick();
            _unityFixedUnscaleTime.Tick();
        }
    }
}
#endif