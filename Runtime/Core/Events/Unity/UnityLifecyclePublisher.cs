/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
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
            GlobalEvents.FrameUpdateSubject?.Publish(new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble));
        }

        private void LateUpdate()
        {
            GlobalEvents.UnityLateUpdateSubject?.Publish(new FrameUpdateEvent(Time.deltaTime, Time.unscaledDeltaTime, Time.timeAsDouble, Time.unscaledTimeAsDouble));
        }

        private void FixedUpdate()
        {
            GlobalEvents.UnityFixedUpdateSubject?.Publish(new FrameUpdateEvent(Time.fixedDeltaTime, Time.fixedUnscaledDeltaTime, Time.fixedTimeAsDouble, Time.fixedUnscaledTimeAsDouble));
        }

        private void OnApplicationQuit()
        {
            GlobalEvents.ApplicationQuitSubject?.Publish();
        }
    }
}
#endif