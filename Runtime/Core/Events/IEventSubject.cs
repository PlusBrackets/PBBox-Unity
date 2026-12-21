/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Events
{
    public interface IEventSubject
    {
        /// <summary>
        /// 订阅事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行</param>
        /// <returns>事件订阅Handle，可用于管理订阅的生命周期</returns>
        EventSubscription Subscribe(Delegate handler, short order = 0);
        /// <summary>
        /// 取消订阅事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行，需要和订阅时的order保持一致</param>
        void Unsubscribe(Delegate handler, short order = 0);
    }
    
    public interface IEventSubjectNoParam : IEventSubject
    {
        /// <summary>
        /// 订阅无参数事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行</param>
        /// <returns>事件订阅对象，可用于管理订阅的生命周期</returns>
        EventSubscription Subscribe(Action handler, short order = 0);
        /// <summary>
        /// 取消订阅无参数事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行，需要和订阅时的order保持一致</param>
        void Unsubscribe(Action handler, short order = 0);
    }

    public interface IEventSubjectGeneric : IEventSubjectNoParam
    {
        /// <summary>
        /// 订阅任意支持参数的事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行</param>
        /// <returns>事件订阅对象，可用于管理订阅的生命周期</returns>
        EventSubscription Subscribe<T>(Action<T> handler, short order = 0);
        /// <summary>
        /// 取消订阅任意支持参数的事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行，需要和订阅时的order保持一致</param>
        void Unsubscribe<T>(Action<T> handler, short order = 0);
        /// <summary>
        /// 订阅任意支持参数的事件（按引用传递）
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行</param>
        /// <returns>事件订阅对象，可用于管理订阅的生命周期</returns>
        EventSubscription Subscribe<T>(ActionIn<T> handler, short order = 0);
        /// <summary>
        /// 取消订阅任意支持参数的事件（按引用传递）
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行，需要和订阅时的order保持一致</param>
        void Unsubscribe<T>(ActionIn<T> handler, short order = 0);
    }

    public interface IEventSubject<T> : IEventSubject
    {
        /// <summary>
        /// 订阅特定事件类型的事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行</param>
        /// <returns>事件订阅对象，可用于管理订阅的生命周期</returns>
        EventSubscription Subscribe(Action<T> handler, short order = 0);
        /// <summary>
        /// 取消订阅特定事件类型的事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行，需要和订阅时的order保持一致</param>
        void Unsubscribe(Action<T> handler, short order = 0);
    }

    public interface IEventSubjectIn<T> : IEventSubject
    {
        /// <summary>
        /// 订阅特定事件类型的按引用传递的事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行</param>
        /// <returns>事件订阅对象，可用于管理订阅的生命周期</returns>
        EventSubscription Subscribe(ActionIn<T> handler, short order = 0);
        /// <summary>
        /// 取消订阅特定事件类型的按引用传递的事件
        /// </summary>
        /// <param name="order">handler执行的顺序，值越小越先执行，需要和订阅时的order保持一致</param>
        void Unsubscribe(ActionIn<T> handler, short order = 0);
    }

    /// <summary>
    /// 事件发布者接口的基接口
    /// </summary>
    public interface IEventPublisherBase{}

    public interface IEventPublisher : IEventPublisherBase
    {
        void Publish();
    }

    public interface IEventPublisher<T> : IEventPublisherBase
    {
        void Publish(T eventData);

        /// <remarks>按引用传递的事件数据，用于大型结构体</remarks>
        void Publish(in T eventData);
    }

    public interface IEventPublisherGeneric : IEventPublisher
    {
        void Publish<T>(T eventData);
        /// <summary>
        /// 发布事件，传入事件数据（按引用传递），用于大型结构体
        /// </summary>
        void Publish<T>(in T eventData);
    }
}