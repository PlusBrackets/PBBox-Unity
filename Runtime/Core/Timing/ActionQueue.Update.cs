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
    public sealed partial class ActionQueue2
    {
        private readonly struct AQEntry
        {
            public readonly int Version;
            public readonly ActionQueue2 Queue;

            public bool IsValid()
            {
                return Queue != null && Queue._updateVersion == Version;
            }

            public AQEntry(ActionQueue2 queue)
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
        private bool _isRegisterToUpdate = false;

        internal static void UpdateQueues(in FrameUpdateEvent ev)
        {
            UpdateEntries(_updateEntries);
        }

        internal static void UdpateLateQueues(in FrameUpdateEvent ev)
        {
            UpdateEntries(_lateUpdateEntries);
        }

#if UNITY_5_3_OR_NEWER
        internal static void UpdateFixedQueues(in FrameUpdateEvent ev)
        {
            UpdateEntries(_fixedUpdateEntries);
        }
#endif

        private static void RegisterToUpdate(ActionQueue2 queue, UpdateTiming timing)
        {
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
            queue._isRegisterToUpdate = true;
        }

        private static void UnregisterFromUpdate(ActionQueue2 queue)
        {
            queue._isRegisterToUpdate = false;
            unchecked
            {
                queue._updateVersion++;
            }
        }

        private static void UpdateEntries(List<AQEntry> entries)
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