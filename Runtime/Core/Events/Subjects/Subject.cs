/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Events
{
    public sealed class Subject : SubjectBase<Action>, IEventSubjectNoParam, IEventPublisher
    {
        public void Publish()
        {
            if (_isPublishing)
            {
                throw new InvalidOperationException("Cannot publish while already publishing.");
            }
            _isPublishing = true;
            foreach (var kvp in _handlers)
            {
                var handlerList = kvp.Value;
                var rawList = handlerList.RawItems;
                handlerList.RemoveInvalidItemsIfNeeded();
                for (int i = 0; i < rawList.Count; i++)
                {
                    var handler = rawList[i];
                    if (handler == null)
                    {
                        continue;
                    }
                    try
                    {
                        handler.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"Exception occurred while invoking handler: {ex}", nameof(Subject), Log.PBBoxLoggerName);
                    }
                }
            }
            _isPublishing = false;
        }

        public EventSubscription Subscribe(Action handler, short order = 0)
        {
            AddHandler(handler, order);
            return new EventSubscription(this, handler, order);
        }

        public void Unsubscribe(Action handler, short order = 0)
        {
            RemoveHandler(handler, order);
        }

        protected override Action ToWapperHandlerForSubscribe(Delegate handler)
        {
            if (handler is Action action)
            {
                return action;
            }
            else
            {
                throw new ArgumentException("Handler is not of the correct type.", nameof(handler));
            }
        }
    }

    public sealed class SubjectIn<T> : SubjectBase<ActionIn<T>>, IEventSubjectIn<T>, IEventPublisher<T> where T : struct
    {
        public void Publish(in T eventData)
        {
            if (_isPublishing)
            {
                throw new InvalidOperationException("Cannot publish while already publishing.");
            }
            _isPublishing = true;
            foreach (var kvp in _handlers)
            {
                var handlerList = kvp.Value;
                var rawList = handlerList.RawItems;
                handlerList.RemoveInvalidItemsIfNeeded();
                for (int i = 0; i < rawList.Count; i++)
                {
                    var handler = rawList[i];
                    if (handler == null)
                    {
                        continue;
                    }
                    try
                    {
                        handler.Invoke(eventData);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"Exception occurred while invoking handler: {ex}", nameof(SubjectIn<T>), Log.PBBoxLoggerName);
                    }
                }
            }
            _isPublishing = false;
        }

        public void Publish(T eventData) => Publish(in eventData);

        public EventSubscription Subscribe(ActionIn<T> handler, short order = 0)
        {
            AddHandler(handler, order);
            return new EventSubscription(this, handler, order);
        }

        public void Unsubscribe(ActionIn<T> handler, short order = 0)
        {
            RemoveHandler(handler, order);
        }

        protected override ActionIn<T> ToWapperHandlerForSubscribe(Delegate handler)
        {
            if (handler is Action action)
            {
                return (in T _) => action.Invoke();
            }
            if (handler is ActionIn<T> actionT)
            {
                return actionT;
            }
            else
            {
                throw new ArgumentException("Handler is not of the correct type.", nameof(handler));
            }
        }
    }

    public sealed class Subject<T> : SubjectBase<Action<T>>, IEventSubject<T>, IEventPublisher<T>
    {
        public void Publish(T eventData)
        {
            if (_isPublishing)
            {
                throw new InvalidOperationException("Cannot publish while already publishing.");
            }
            _isPublishing = true;
            foreach (var kvp in _handlers)
            {
                var handlerList = kvp.Value;
                var rawList = handlerList.RawItems;
                handlerList.RemoveInvalidItemsIfNeeded();
                for (int i = 0; i < rawList.Count; i++)
                {
                    var handler = rawList[i];
                    if (handler == null)
                    {
                        continue;
                    }
                    try
                    {
                        handler.Invoke(eventData);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"Exception occurred while invoking handler: {ex}", nameof(Subject<T>), Log.PBBoxLoggerName);
                    }
                }
            }
            _isPublishing = false;
        }

        public void Publish(in T eventData) => Publish(eventData);

        public EventSubscription Subscribe(Action<T> handler, short order = 0)
        {
            AddHandler(handler, order);
            return new EventSubscription(this, handler, order);
        }

        public void Unsubscribe(Action<T> handler, short order = 0)
        {
            RemoveHandler(handler, order);
        }

        protected override Action<T> ToWapperHandlerForSubscribe(Delegate handler)
        {
            if (handler is Action action)
            {
                return _ => action.Invoke();
            }
            if (handler is Action<T> actionT)
            {
                return actionT;
            }
            else
            {
                throw new ArgumentException("Handler is not of the correct type.", nameof(handler));
            }
        }
    }

}