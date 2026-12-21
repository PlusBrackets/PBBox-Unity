/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Events
{
    /// <summary>
    /// 封装Delegate，方便使用EventSubscription，Publish用ActionSubject.Event?.Invoke()代替
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public sealed class DelegateSubject<T> : IEventSubject where T : Delegate
    {
        public T Event { get; private set; }

        /// <summary>
        /// 订阅事件
        /// </summary>
        /// <param name="handler"></param>
        /// <returns>返回事件订阅结构体，用于管理订阅的生命周期</returns>
        public EventSubscription Subscribe(T handler)
        {
            Event = Delegate.Combine(Event, handler) as T;
            return new EventSubscription(this, handler, 0);
        }

        /// <summary>
        /// 取消订阅事件
        /// </summary>
        /// <param name="handler"></param>
        public void Unsubscribe(T handler)
        {
            Event = Delegate.Remove(Event, handler) as T;
        }

        EventSubscription IEventSubject.Subscribe(Delegate handler, short order)
        {
            if (handler is T typedHandler)
            {
                return Subscribe(typedHandler);
            }
            return EventSubscription.Empty;
        }

        void IEventSubject.Unsubscribe(Delegate handler, short order)
        {
            if (handler is T typedHandler)
            {
                Unsubscribe(typedHandler);
            }
        }
    }
}