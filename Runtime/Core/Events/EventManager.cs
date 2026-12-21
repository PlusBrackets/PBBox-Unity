/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Core.Singletons;
using PBBox.Core.Timing;

namespace PBBox.Core.Events
{
    /// <summary>
    /// <para>默认事件管理器，用于管理和调度各种事件的订阅和发布</para>
    /// <para>支持按类型和按ID的事件订阅与发布，提供延迟发布机制</para>
    /// <para>有较好且稳定的订阅和取消订阅性能，发布遍历性能比多播委托稍慢(10000+事件时为多播委托的2倍左右)</para>
    /// </summary>
    [SingletonPriority(-1)]
    public sealed partial class EventManager : IEventManager, ISingletonCreateHandler, ISingletonDestroyHandler, IDisposable
    {
        private Dictionary<Type, SubjectContainer> _typedSubjects = new Dictionary<Type, SubjectContainer>();
        private Dictionary<int, GenericSubjectContainer> _idSubjects = new Dictionary<int, GenericSubjectContainer>();

        private EventSubscription _updateFrameSubscription;
        private List<PendingEventBase> _pendingEvents;
        private List<PendingEventBase> _pendingEventsTemp;
        private bool _isDisposed = false;

        void ISingletonCreateHandler.OnCreateAsSingleton()
        {
            _updateFrameSubscription = FrameUpdateEvents.OnLateUpdateInternal.Subscribe(Update, 100);
        }

        void ISingletonDestroyHandler.OnDestroyAsSingleton()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }
            _isDisposed = true;
            _updateFrameSubscription.Dispose();
            _pendingEvents?.Clear();
            _pendingEventsTemp?.Clear();
            _pendingEvents = null;
            _pendingEventsTemp = null;
            _typedSubjects = null;
            _idSubjects = null;
            if(IEventManager.InstanceRaw == this)
            {
                IEventManager.Destroy();
            }
        }

        private void Update(in FrameUpdateEvent ev)
        {
            PublishLaterEvents();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void PublishLaterEvents()
        {
            if (_pendingEvents != null && _pendingEvents.Count > 0)
            {
                var temp = _pendingEvents;
                _pendingEvents = _pendingEventsTemp;
                _pendingEventsTemp = temp;
                foreach (var pendingEvent in _pendingEventsTemp)
                {
                    pendingEvent.Publish();
                }
                _pendingEventsTemp.Clear();
            }
        }

        private void EnqueueLaterEvent(PendingEventBase pendingEvent)
        {
            if (_pendingEvents == null)
            {
                _pendingEvents = new List<PendingEventBase>();
            }
            _pendingEvents.Add(pendingEvent);
        }
       
        
        #region Typed Event Methods
        public EventSubscription Subscribe<T>(Action<T> handler, short order = 0, bool isLater = false) where T : IEvent
        {
            var subject = GetOrCreateSubject<T>(isLater) as Subject<T>;
            if (subject == null)
            {
                throw new InvalidOperationException($"Subject for type {typeof(T)} not found.");
            }
            return subject.Subscribe(handler, order);
        }

        public void Unsubscribe<T>(Action<T> handler, short order = 0, bool isLater = false) where T : IEvent
        {
            var subject = GetSubject<T>(isLater) as Subject<T>;
            subject?.Unsubscribe(handler, order);
        }

        public void Publish<T>(T eventData, Action<T> afterPublish = null) where T : IEvent
        {
            var type = typeof(T);
            if (!_typedSubjects.TryGetValue(type, out var container))
            {
                return;
            }
            var subject = container.Subject as Subject<T>;
            if(subject == null)
            {
                throw new InvalidOperationException($"Subject for type {typeof(T)} not found.");
            }
            if (container.SubjectLater != null && container.SubjectLater is Subject<T> laterSubject)
            {
                EnqueueLaterEvent(PendingEvent<T>.Rent(laterSubject, eventData, afterPublish));
                subject.Publish(eventData);
            }
            else
            {
                subject.Publish(eventData);
                afterPublish?.Invoke(eventData);
            }
        }

        #endregion

        #region Typed Event Methods with In-Parameter

        public EventSubscription Subscribe<T>(ActionIn<T> handler, short order = 0, bool isLater = false) where T : struct, IEvent
        {
            var subject = GetOrCreateSubject<T>(isLater) as SubjectIn<T>;
            if(subject == null)
            {
                throw new InvalidOperationException($"SubjectIn for type {typeof(T)} not found.");
            }
            return subject.Subscribe(handler, order);
        }

        public void Unsubscribe<T>(ActionIn<T> handler, short order = 0, bool isLater = false) where T : struct, IEvent
        {
            var subject = GetSubject<T>(isLater) as SubjectIn<T>;
            subject?.Unsubscribe(handler, order);
        }

        public void Publish<T>(in T eventData, Action<T> afterPublish = null) where T : struct, IEvent
        {
            var type = typeof(T);
            if (!_typedSubjects.TryGetValue(type, out var container))
            {
                return;
            }
            var subject = container.Subject as SubjectIn<T>;
            if(subject == null)
            {
                throw new InvalidOperationException($"SubjectIn for type {typeof(T)} not found.");
            }
            if (container.SubjectLater != null && container.SubjectLater is SubjectIn<T> laterSubject)
            {
                EnqueueLaterEvent(PendingEventIn<T>.Rent(laterSubject, eventData, afterPublish));
                subject.Publish(in eventData);
            }
            else
            {
                subject.Publish(in eventData);
                afterPublish?.Invoke(eventData);
            }
        }
        #endregion

        #region Generic Event Methods

        public EventSubscription SubscribeGeneric(int eventId, Delegate handler, short order = 0, bool isLater = false)
        {
            var subject = GetOrCreateSubjectInternal(eventId, isLater);
            return subject.Subscribe(handler, order);
        }

        public void UnsubscribeGeneric(int eventId, Delegate handler, short order = 0, bool isLater = false)
        {
            var subject = GetSubjectInternal(eventId, isLater);
            subject?.Unsubscribe(handler, order);
        }

        public void Publish<TData>(int eventId, TData eventData, Action<TData> afterPublish = null)
        {
            if (!_idSubjects.TryGetValue(eventId, out var container))
            {
                return;
            }
            if (container.SubjectLater != null)
            {
                EnqueueLaterEvent(PendingEvent<TData>.Rent(container.SubjectLater, eventData, afterPublish));
                container.Subject.Publish(eventData);
            }
            else
            {
                container.Subject.Publish(eventData);
                afterPublish?.Invoke(eventData);
            }
        }

        public void Publish<TData>(int eventId, in TData eventData, Action<TData> afterPublish = null) where TData : struct
        {
            if (!_idSubjects.TryGetValue(eventId, out var container))
            {
                return;
            }
            if (container.SubjectLater != null)
            {
                EnqueueLaterEvent(PendingEventIn<TData>.Rent(container.SubjectLater, eventData, afterPublish));
                container.Subject.Publish(in eventData);
            }
            else
            {
                container.Subject.Publish(in eventData);
                afterPublish?.Invoke(eventData);
            }
        }

        public void Publish(int eventId, Action afterPublish = null)
        {
            if (!_idSubjects.TryGetValue(eventId, out var container))
            {
                return;
            }
            if (container.SubjectLater != null)
            {
                EnqueueLaterEvent(PendingEvent.Rent(container.SubjectLater, afterPublish));
                container.Subject.Publish();
            }
            else
            {
                container.Subject.Publish();
                afterPublish?.Invoke();
            }
        }

        public EventSubscription Subscribe<TData>(int eventId, Action<TData> handler, short order = 0, bool isLater = false)
        {
            var subject = GetOrCreateSubjectInternal(eventId, isLater);
            return subject.Subscribe(handler, order);
        }

        public EventSubscription Subscribe<TData>(int eventId, ActionIn<TData> handler, short order = 0, bool isLater = false)
        {
            var subject = GetOrCreateSubjectInternal(eventId, isLater);
            return subject.Subscribe(handler, order);
        }

        public EventSubscription Subscribe(int eventId, Action handler, short order = 0, bool isLater = false)
        {
            var subject = GetOrCreateSubjectInternal(eventId, isLater);
            return subject.Subscribe(handler, order);
        }

        public void Unsubscribe<TData>(int eventId, Action<TData> handler, short order = 0, bool isLater = false)
        {
            var subject = GetSubjectInternal(eventId, isLater);
            subject?.Unsubscribe(handler, order);
        }

        public void Unsubscribe<TData>(int eventId, ActionIn<TData> handler, short order = 0, bool isLater = false)
        {
            var subject = GetSubjectInternal(eventId, isLater);
            subject?.Unsubscribe(handler, order);
        }

        public void Unsubscribe(int eventId, Action handler, short order = 0, bool isLater = false)
        {
            var subject = GetSubjectInternal(eventId, isLater);
            subject?.Unsubscribe(handler, order);
        }

        #endregion

    }
}