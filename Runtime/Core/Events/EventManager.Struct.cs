/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using PBBox.Core.Pooling;
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PBBox.Core.Events
{
    public sealed partial class EventManager : IEventSubjectManager2
    {
        #region Subject Manager
        public IEventSubject GetOrCreateSubject<T>(bool isLaterSubject = false) where T : IEvent
        {
            var type = typeof(T);
            if (!_typedSubjects.TryGetValue(type, out var container))
            {
                container = SubjectContainer.CreateAsSubject<T>();
                _typedSubjects[type] = container;
            }
            return isLaterSubject ? container.SubjectLater : container.Subject;
        }

        public IEventSubject GetOrCreateSubjectIn<T>(bool isLaterSubject = false) where T : struct, IEvent
        {
            var type = typeof(T);
            if (!_typedSubjects.TryGetValue(type, out var container))
            {
                container = SubjectContainer.CreateAsSubjectIn<T>();
                _typedSubjects[type] = container;
            }
            return isLaterSubject ? container.SubjectLater : container.Subject;
        }

        public IEventSubject GetOrCreateSubject(int eventId, bool isLater = false)
            => GetOrCreateSubjectInternal(eventId, isLater);

        private GenericSubject GetOrCreateSubjectInternal(int eventId, bool isLater = false)
        {
            if (!_idSubjects.TryGetValue(eventId, out var container))
            {
                container = GenericSubjectContainer.Create();
                _idSubjects[eventId] = container;
            }
            return isLater ? container.SubjectLater : container.Subject;
        }

        public IEventSubject GetSubject<T>(bool isLater = false) where T : IEvent
        {
            var type = typeof(T);
            if (_typedSubjects.TryGetValue(type, out var container))
            {
                return isLater ? container.SubjectLater : container.Subject;
            }
            return null;
        }

        public IEventSubject GetSubjectIn<T>(bool isLater = false) where T : struct, IEvent
        {
            var type = typeof(T);
            if (_typedSubjects.TryGetValue(type, out var container))
            {
                return isLater ? container.SubjectLater : container.Subject;
            }
            return null;
        }

        public IEventSubject GetSubject(int eventId, bool isLater = false)
            => GetSubjectInternal(eventId, isLater);

        private GenericSubject GetSubjectInternal(int eventId, bool isLater = false)
        {
            if (!_idSubjects.TryGetValue(eventId, out var container))
            {
                return null;
            }
            return isLater ? container.SubjectLater : container.Subject;
        }
        #endregion

        private struct SubjectContainer
        {
            public readonly IEventSubject Subject;
            public readonly IEventSubject SubjectLater;

            private SubjectContainer(IEventSubject defaultSubject, IEventSubject defaultSubjectLater)
            {
                Subject = defaultSubject;
                SubjectLater = defaultSubjectLater;
            }

            public static SubjectContainer CreateAsSubject<T>()
            {
                return new SubjectContainer(new Subject<T>(), new Subject<T>());
            }

            public static SubjectContainer CreateAsSubjectIn<T>() where T : struct
            {
                return new SubjectContainer(new SubjectIn<T>(), new SubjectIn<T>());
            }
        }

        public struct GenericSubjectContainer
        {
            public readonly GenericSubject Subject;
            public readonly GenericSubject SubjectLater;

            private GenericSubjectContainer(GenericSubject defaultSubject, GenericSubject defaultSubjectLater)
            {
                Subject = defaultSubject;
                SubjectLater = defaultSubjectLater;
            }

            public static GenericSubjectContainer Create()
            {
                return new GenericSubjectContainer(new GenericSubject(), new GenericSubject());
            }
        }


        private abstract class PendingEventBase
        {
            public abstract void Publish();
        }

        private sealed partial class PendingEvent : PendingEventBase, ILinkedPoolEntry<PendingEvent>
        {
#if UNITY_5_3_OR_NEWER
            [AutoStaticsCleanup]
#endif
            private static LinkedPoolLite<PendingEvent> _sharedPool
                = new LinkedPoolLite<PendingEvent>(static _ => new PendingEvent()).SetAutoClearExpried(true);

            public static PendingEvent Rent(GenericSubject subject, Action afterPublish)
            {
                var pendingEvent = _sharedPool.Rent();
                pendingEvent.Subject = subject;
                pendingEvent.AfterPublish = afterPublish;
                return pendingEvent;
            }

            public GenericSubject Subject;
            public Action AfterPublish;
            public PendingEvent Next { get; set; }

            public override void Publish()
            {
                Subject.Publish();
                AfterPublish?.Invoke();
                Subject = null;
                AfterPublish = null;
                _sharedPool.Return(this);
            }
        }

        private sealed partial class PendingEvent<TData> : PendingEventBase, ILinkedPoolEntry<PendingEvent<TData>>
        {
#if UNITY_5_3_OR_NEWER
            [AutoStaticsCleanup]
#endif
            private static LinkedPoolLite<PendingEvent<TData>> _sharedPool
                = new LinkedPoolLite<PendingEvent<TData>>(static _ => new PendingEvent<TData>()).SetAutoClearExpried(true);

            public Subject<TData> Subject;
            public GenericSubject SubjectGeneric;
            private TData _eventData;
            public Action<TData> AfterPublish;
            public PendingEvent<TData> Next { get; set; }

            public static PendingEvent<TData> Rent(Subject<TData> subject, TData eventData, Action<TData> afterPublish)
            {
                var pendingEvent = _sharedPool.Rent();
                pendingEvent.Subject = subject;
                pendingEvent.SubjectGeneric = null;
                pendingEvent._eventData = eventData;
                pendingEvent.AfterPublish = afterPublish;
                return pendingEvent;
            }

            public static PendingEvent<TData> Rent(GenericSubject subjectGeneric, TData eventData, Action<TData> afterPublish)
            {
                var pendingEvent = _sharedPool.Rent();
                pendingEvent.Subject = null;
                pendingEvent.SubjectGeneric = subjectGeneric;
                pendingEvent._eventData = eventData;
                pendingEvent.AfterPublish = afterPublish;
                return pendingEvent;
            }

            public override void Publish()
            {
                Subject?.Publish(_eventData);
                SubjectGeneric?.Publish(_eventData);
                AfterPublish?.Invoke(_eventData);
                Subject = null;
                SubjectGeneric = null;
                _eventData = default;
                AfterPublish = null;
                _sharedPool.Return(this);
            }
        }

        private sealed partial class PendingEventIn<TData> : PendingEventBase, ILinkedPoolEntry<PendingEventIn<TData>> where TData : struct
        {
#if UNITY_5_3_OR_NEWER
            [AutoStaticsCleanup]
#endif
            private static LinkedPoolLite<PendingEventIn<TData>> _sharedPool
                = new LinkedPoolLite<PendingEventIn<TData>>(static _ => new PendingEventIn<TData>()).SetAutoClearExpried(true);

            public static PendingEventIn<TData> Rent(SubjectIn<TData> subject, in TData eventData, Action<TData> afterPublish)
            {
                var pendingEvent = _sharedPool.Rent();
                pendingEvent.Subject = subject;
                pendingEvent.SubjectGeneric = null;
                pendingEvent._eventData = eventData;
                pendingEvent.AfterPublish = afterPublish;
                return pendingEvent;
            }

            public static PendingEventIn<TData> Rent(GenericSubject subjectGeneric, in TData eventData, Action<TData> afterPublish)
            {
                var pendingEvent = _sharedPool.Rent();
                pendingEvent.Subject = null;
                pendingEvent.SubjectGeneric = subjectGeneric;
                pendingEvent._eventData = eventData;
                pendingEvent.AfterPublish = afterPublish;
                return pendingEvent;
            }

            public SubjectIn<TData> Subject;
            public GenericSubject SubjectGeneric;
            private TData _eventData;
            public Action<TData> AfterPublish;

            public PendingEventIn<TData> Next { get; set; }


            public override void Publish()
            {
                Subject?.Publish(in _eventData);
                SubjectGeneric?.Publish(in _eventData);
                AfterPublish?.Invoke(_eventData);
                Subject = null;
                SubjectGeneric = null;
                _eventData = default;
                AfterPublish = null;
                _sharedPool.Return(this);
            }
        }
    }
}