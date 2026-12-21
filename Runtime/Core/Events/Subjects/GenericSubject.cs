/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Events
{
    public sealed class GenericSubject : SubjectBase<Delegate>, IEventSubjectGeneric, IEventPublisherGeneric
    {
        public void Publish<T>(T eventData)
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
                        if (handler is Action<T> actionT)
                        {
                            actionT.Invoke(eventData);
                        }
                        else if (handler is Action action)
                        {
                            action.Invoke();
                        }
                        else if (handler is ActionIn<T> actionInT)
                        {
                            actionInT.Invoke(in eventData);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"Exception occurred while invoking handler: {ex}", nameof(GenericSubject), Log.PBBoxLoggerName);
                    }
                }
            }
            _isPublishing = false;
        }

        public void Publish<T>(in T eventData)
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
                        if (handler is ActionIn<T> actionInT)
                        {
                            actionInT.Invoke(in eventData);
                        }
                        else if (handler is Action action)
                        {
                            action.Invoke();
                        }
                        else if (handler is Action<T> actionT)
                        {
                            actionT.Invoke(eventData);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"Exception occurred while invoking handler: {ex}", nameof(GenericSubject), Log.PBBoxLoggerName);
                    }
                }
            }
            _isPublishing = false;
        }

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
                        if (handler is Action action)
                        {
                            action.Invoke();
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"Exception occurred while invoking handler: {ex}", nameof(GenericSubject), Log.PBBoxLoggerName);
                    }
                }
            }
            _isPublishing = false;
        }

        public EventSubscription Subscribe<T>(Action<T> handler, short order = 0)
        {
            AddHandler(handler, order);
            return new EventSubscription(this, handler, order);
        }

        public EventSubscription Subscribe<T>(ActionIn<T> handler, short order = 0)
        {
            AddHandler(handler, order);
            return new EventSubscription(this, handler, order);
        }

        public EventSubscription Subscribe(Action handler, short order = 0)
        {
            AddHandler(handler, order);
            return new EventSubscription(this, handler, order);
        }

        public void Unsubscribe<T>(Action<T> handler, short order = 0)
        {
            RemoveHandler(handler, order);
        }

        public void Unsubscribe<T>(ActionIn<T> handler, short order = 0)
        {
            RemoveHandler(handler, order);
        }

        public void Unsubscribe(Action handler, short order = 0)
        {
            RemoveHandler(handler, order);
        }

        protected override Delegate ToWapperHandlerForSubscribe(Delegate handler)
        {
            return handler;
        }
    }
}