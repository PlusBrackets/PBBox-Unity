/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using PBBox.Core.Timing;
using UnityEngine;

namespace PBBox.Core.Timing.Unity
{
    [DisallowMultipleComponent, AddComponentMenu(""), DefaultExecutionOrder(-1000)]
    internal class UnityUpdateHandler : MonoBehaviour
    {
        private static UnityUpdateHandler _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("UnityUpdateHandler");
                go.hideFlags = HideFlags.HideAndDontSave;
                _instance = go.AddComponent<UnityUpdateHandler>();
                DontDestroyOnLoad(go);
            }
        }

        private void OnDestroy()
        {
            _instance = null;
        }

        private void Awake()
        {
            var ev = new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble);
            var fixedEv = new FrameUpdateEvent(Time.fixedDeltaTime, Time.fixedUnscaledDeltaTime, Time.fixedTimeAsDouble, Time.fixedUnscaledTimeAsDouble);
            Clocks.Initialize(in ev);
            Schedule.Initialize(in ev);
            Clocks.FixedUpdate(in fixedEv);
            Schedule.InitializeUnity(in fixedEv);
            ActionQueue.Initialize();
        }

        private void Update()
        {
            var ev = new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble);
            Clocks.Update(in ev);
            Schedule.Update(in ev);
            FrameUpdateEvents.Update(in ev);
        }

        private void LateUpdate()
        {
            var ev = new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble);
            FrameUpdateEvents.LateUpdate(in ev);
        }

        private void FixedUpdate()
        {
            var ev = new FrameUpdateEvent(Time.fixedDeltaTime, Time.fixedUnscaledDeltaTime, Time.fixedTimeAsDouble, Time.fixedUnscaledTimeAsDouble);
            Clocks.FixedUpdate(in ev);
            Schedule.FixedUpdate(in ev);
            FrameUpdateEvents.FixedUpdate(in ev);
        }
    }
}
#endif