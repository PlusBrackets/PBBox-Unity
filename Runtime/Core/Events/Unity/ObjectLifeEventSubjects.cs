/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace PBBox.Core.Events.Unity
{
    /// <summary>
    /// 监听对象生命周期事件的组件，包括启用、禁用和销毁事件。
    /// 使用SimpleEventSubject处理事件，请避免频繁大量订阅和移除操作（耗时）。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("PBBox/Events/Object Life Event Subjects")]
    public class ObjectLifeEventSubjects : MonoBehaviour
    {
        private ActionSubject<GameObject> _onEnabled = null;
        private ActionSubject<GameObject> _onDisabled = null;
        private ActionSubject<GameObject> _onDestroyed = null;

        public IEventSubject<GameObject> OnEnabled
        {
            get
            {
                if (_onEnabled == null)
                {
                    _onEnabled = new ActionSubject<GameObject>();
                }
                return _onEnabled;
            }
        }
        public IEventSubject<GameObject> OnDisabled
        {
            get
            {
                if (_onDisabled == null)
                {
                    _onDisabled = new ActionSubject<GameObject>();
                }
                return _onDisabled;
            }
        }
        public IEventSubject<GameObject> OnDestroyed
        {
            get
            {
                if (_onDestroyed == null)
                {
                    _onDestroyed = new ActionSubject<GameObject>();
                }
                return _onDestroyed;
            }
        }

        private void OnEnable()
        {
            _onEnabled?.Publish(gameObject);
        }

        private void OnDisable()
        {
            _onDisabled?.Publish(gameObject);
        }

        private void OnDestroy()
        {
            _onDestroyed?.Publish(gameObject);
        }

    }
}

namespace PBBox
{
    using PBBox.Core.Events;
    using PBBox.Core.Events.Unity;

    public static partial class PBExtensions
    {
        public static IEventSubject<GameObject> OnEnabledEvent(this GameObject gameObject)
        {
            return gameObject.GetOrAddComponent<ObjectLifeEventSubjects>().OnEnabled;
        }

        public static IEventSubject<GameObject> OnDisabledEvent(this GameObject gameObject)
        {
            return gameObject.GetOrAddComponent<ObjectLifeEventSubjects>().OnDisabled;
        }

        public static IEventSubject<GameObject> OnDestroyedEvent(this GameObject gameObject)
        {
            return gameObject.GetOrAddComponent<ObjectLifeEventSubjects>().OnDestroyed;
        }
    }
}
#endif