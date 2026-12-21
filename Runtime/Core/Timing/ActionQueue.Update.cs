/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace PBBox.Core.Timing
{
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public sealed partial class ActionQueue
    {
        private readonly struct AQEntry
        {
            public readonly int Version;
            public readonly ActionQueue Queue;

            public bool IsValid()
            {
                return Queue != null && Queue._updateVersion == Version;
            }

            public AQEntry(ActionQueue queue)
            {
                Queue = queue;
                Version = queue._updateVersion;
            }
        }

        private static List<AQEntry> _updateEntries = new List<AQEntry>();
        private static List<AQEntry> _lateUpdateEntries = new List<AQEntry>();
        #if UNITY_5_3_OR_NEWER
        private static List<AQEntry> _fixedUpdateEntries = new List<AQEntry>();
#endif

        private int _updateVersion;
        /// <summary>
        /// 是否已注册到更新循环
        /// </summary>
        private bool _isRegisteredToUpdate = false;

        internal static void Initialize()
        {
            FrameUpdateEvents.OnUpdateInternal.Subscribe(ActionQueue.UpdateQueues, 5);
            FrameUpdateEvents.OnLateUpdateInternal.Subscribe(ActionQueue.UdpateLateQueues, 5); 
#if UNITY_5_3_OR_NEWER
            FrameUpdateEvents.OnFixedUpdateInternal.Subscribe(ActionQueue.UpdateFixedQueues, 5);
#endif
        }

        internal static void UpdateQueues(in FrameUpdateEvent ev)
        {
            UpdateQueueEntries(_updateEntries);
        }

        internal static void UdpateLateQueues(in FrameUpdateEvent ev)
        {
            UpdateQueueEntries(_lateUpdateEntries);
        }

#if UNITY_5_3_OR_NEWER
        internal static void UpdateFixedQueues(in FrameUpdateEvent ev)
        {
            UpdateQueueEntries(_fixedUpdateEntries);
        }
#endif

        private static void RegisterToUpdate(ActionQueue queue, UpdateTiming timing)
        {
            if(queue._isRegisteredToUpdate)
            {
                Log.Error("ActionQueue is already registered to update.", nameof(ActionQueue), Log.PBBoxLoggerName);
                return;
            }
            switch (timing)
            {
                case UpdateTiming.GameUpdate:
                    _updateEntries.Add(new AQEntry(queue));
                    break;
                case UpdateTiming.LateUpdate:
                    _lateUpdateEntries.Add(new AQEntry(queue));
                    break;
                case UpdateTiming.FixedUpdate:
#if UNITY_5_3_OR_NEWER
                    _fixedUpdateEntries.Add(new AQEntry(queue));
#endif
                    break;
            }
            queue._isRegisteredToUpdate = true;
        }

        private static void UnregisterFromUpdate(ActionQueue queue)
        {
            if (queue._isRegisteredToUpdate)
            {
                queue._isRegisteredToUpdate = false;
                unchecked
                {
                    queue._updateVersion++;
                }
            }
        }

        private static void UpdateQueueEntries(List<AQEntry> entries)
        {
            int readIndex = 0;
            int writeIndex = 0;
            while (readIndex < entries.Count)
            {
                if (entries[readIndex].IsValid())
                {
                    entries[readIndex].Queue.ProcessActions();
                    if (writeIndex != readIndex)
                    {
                        entries[writeIndex] = entries[readIndex];
                    }
                    writeIndex++;
                }
                readIndex++;
            }
            if (writeIndex < entries.Count)
            {
                entries.RemoveRange(writeIndex, entries.Count - writeIndex);
            }
        }

    }
}