/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using PBBox.Core.Timing;
using UnityEngine;

namespace PBBox.Core.Events.Unity
{
    [DisallowMultipleComponent, AddComponentMenu("")]
    internal class UnityLifecyclePublisher : MonoBehaviour
    {
        private static UnityLifecyclePublisher _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("GameLifecyclePublisher");
                go.hideFlags = HideFlags.HideAndDontSave;
                _instance = go.AddComponent<UnityLifecyclePublisher>();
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
            PBEvents.FrameUpdateSubject?.Publish(in ev);
        }

        private void LateUpdate()
        {
            PBEvents.FrameLateUpdateSubject?.Publish(new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble));
        }

        private void FixedUpdate()
        {
            var ev = new FrameUpdateEvent(Time.fixedDeltaTime, Time.fixedUnscaledDeltaTime, Time.fixedTimeAsDouble, Time.fixedUnscaledTimeAsDouble);
            Clocks.UpdateFixedClocks(in ev);
            PBEvents.UnityFixedUpdateSubject?.Publish(in ev);
        }

        private void OnApplicationQuit()
        {
            PBEvents.ApplicationQuitSubject?.Publish();
        }
    }
}
#endif