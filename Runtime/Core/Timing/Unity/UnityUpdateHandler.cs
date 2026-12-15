/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using PBBox.Core.Timing;
using UnityEngine;

namespace PBBox.Core.Timing.Unity
{
    [DisallowMultipleComponent, AddComponentMenu("")]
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

        private void Update()
        {
            var ev = new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble);
            Clocks.UpdateClocks(in ev);
            Schedule.TickUpdate(in ev);
        }

        private void LateUpdate()
        {
            var ev = new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble);
            Schedule.TickLateUpdate(in ev);
        }

        private void FixedUpdate()
        {
            var ev = new FrameUpdateEvent(Time.fixedDeltaTime, Time.fixedUnscaledDeltaTime, Time.fixedTimeAsDouble, Time.fixedUnscaledTimeAsDouble);
            Clocks.UpdateFixedClocks(in ev);
            Schedule.TickFixedUpdate(in ev);
        }
    }
}
#endif