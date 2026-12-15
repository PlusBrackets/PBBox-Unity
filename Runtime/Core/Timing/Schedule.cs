/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Threading;
using PBBox.Core.Events;
using UnityEngine;

namespace PBBox.Core.Timing
{
    /// <summary>
    /// <para>提供静态访问不同类型调度器的方法</para>
    /// <para>SparseDelay是增删O(log n)的调度方式，但未到期时每次Tick是O(1)，适用于长时稀疏的任务调度</para>
    /// </summary>
    public static partial class Schedule
    {
        private static Scheduler _system = new Scheduler(Clocks.StopwatchCached);
        private static Scheduler _gameTime = new Scheduler(Clocks.GameTime);
        private static Lazy<Scheduler> _dateTime = new Lazy<Scheduler>(() => new Scheduler(Clocks.DateTimeCached));

        internal static EventSubject<FrameUpdateEvent> OnFrameUpdateInternal = new EventSubject<FrameUpdateEvent>();
        internal static EventSubject<FrameUpdateEvent> OnLateUpdateInternal = new EventSubject<FrameUpdateEvent>();

        public static Scheduler System => _system;
        public static Scheduler DateTime => _dateTime.Value;
        public static Scheduler GameTime => _gameTime;
        /// <summary>
        /// 帧更新事件
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnFrameUpdate => OnFrameUpdateInternal;

        /// <summary>
        /// LateUpdate事件，在帧更新事件之后触发
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnLateUpdate => OnLateUpdateInternal;

        internal static void TickUpdate(in FrameUpdateEvent ev)
        {
            _system.Tick();
            _gameTime.Tick();
            if (_dateTime.IsValueCreated)
            {
                _dateTime.Value.Tick();
            }
            TickOtherSchedule();
            OnFrameUpdateInternal?.Publish(in ev);
        }

        internal static void TickLateUpdate(in FrameUpdateEvent ev)
        {
            OnLateUpdateInternal?.Publish(in ev);
        }

        static partial void TickOtherSchedule();

        public static Scheduler Get(Clocks.ClockType clockType)
        {
            return clockType switch
            {
                Clocks.ClockType.Zero => _system,
                Clocks.ClockType.Default => _gameTime,
                Clocks.ClockType.GameTime => _gameTime,
                Clocks.ClockType.Stopwatch => _system,
                Clocks.ClockType.StopwatchCached => _system,
                Clocks.ClockType.DateTime => _dateTime.Value,
                Clocks.ClockType.DateTimeCached => _dateTime.Value,
#if UNITY_5_3_OR_NEWER
                Clocks.ClockType.GameUnscaleTime => _unityUnscaleTime,
                Clocks.ClockType.FixedTime => _unityFixedTime,
                Clocks.ClockType.FixedUnscaleTime => _unityFixedUnscaleTime,
#endif
                Clocks.ClockType.Custom => _system,
                _ => null,
            };
        }

        public static EventSubscription OnUpdate(ActionIn<FrameUpdateEvent> action, UpdateTiming timing = UpdateTiming.GameUpdate, int order = 0)
        {
            switch (timing)
            {
                case UpdateTiming.GameUpdate:
                    return OnFrameUpdateInternal.Subscribe(action, order);
                case UpdateTiming.LateUpdate:
                    return OnLateUpdateInternal.Subscribe(action, order);
                #if UNITY_5_3_OR_NEWER
                case UpdateTiming.FixedUpdate:
                    return OnFixedUpdateInternal.Subscribe(action, order);
                #endif
                default:
                    throw new ArgumentOutOfRangeException(nameof(timing), timing, null);
            }
        }

        public static ScheduleHandle Delay(float delay, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay);
        }

        public static ScheduleHandle Delay(float delay, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, token);
        }

        public static ScheduleHandle Delay(float delay, Action action, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, action);
        }

        public static ScheduleHandle Delay(float delay, Action action, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, action, token);
        }

        public static ScheduleHandle Delay<T>(float delay, Action<T> action, T arg, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, action, arg);
        }

        public static ScheduleHandle Delay<T>(float delay, Action<T> action, T arg, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, action, arg, token);
        }

        public static ScheduleHandle Delay(float delay, Func<float> actionWithCost, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, actionWithCost);
        }

        public static ScheduleHandle Delay(float delay, Func<float> actionWithCost, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, actionWithCost, token);
        }

        public static ScheduleHandle Delay<T>(float delay, Func<T, float> actionWithCost, T arg, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, actionWithCost, arg);
        }

        public static ScheduleHandle Delay<T>(float delay, Func<T, float> actionWithCost, T arg, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Delay(delay, actionWithCost, arg, token);
        }

        public static ScheduleHandle Until(Func<bool> predicate, Action callback = null, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, callback);
        }

        public static ScheduleHandle Until(Func<bool> predicate, CancellationToken token, Action callback = null, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, token, callback);
        }

        public static ScheduleHandle Until<T>(Func<T, bool> predicate, T context, Action<T> callback = null, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, context, callback);
        }

        public static ScheduleHandle Until<T>(Func<T, bool> predicate, T context, CancellationToken token, Action<T> callback = null, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, context, token, callback);
        }

        public static ScheduleHandle Until(Func<bool> predicate, Func<float> callbackWithCost, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, callbackWithCost);
        }

        public static ScheduleHandle Until(Func<bool> predicate, Func<float> callbackWithCost, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, callbackWithCost, token);
        }

        public static ScheduleHandle Until<T>(Func<T, bool> predicate, T context, Func<T, float> callbackWithCost, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, context, callbackWithCost);
        }

        public static ScheduleHandle Until<T>(Func<T, bool> predicate, T context, Func<T, float> callbackWithCost, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).Until(predicate, context, callbackWithCost, token);
        }

        public static ScheduleHandle SparseDelay(double delay, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(delay);
        }

        public static ScheduleHandle SparseDelay(double delay, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(delay, token);
        }

        public static ScheduleHandle SparseDelay(Action callback, double delay, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callback, delay);
        }

        public static ScheduleHandle SparseDelay(Action callback, double delay, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callback, delay, token);
        }

        public static ScheduleHandle SparseDelay<T>(Action<T> callback, T context, double delay, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callback, context, delay);
        }

        public static ScheduleHandle SparseDelay<T>(Action<T> callback, T context, double delay, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callback, context, delay, token);
        }

        public static ScheduleHandle SparseDelay(Func<float> callbackWithCost, double delay, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callbackWithCost, delay);
        }

        public static ScheduleHandle SparseDelay(Func<float> callbackWithCost, double delay, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callbackWithCost, delay, token);
        }

        public static ScheduleHandle SparseDelay<T>(Func<T, float> callbackWithCost, T context, double delay, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callbackWithCost, context, delay);
        }

        public static ScheduleHandle SparseDelay<T>(Func<T, float> callbackWithCost, T context, double delay, CancellationToken token, Clocks.ClockType clockType = Clocks.ClockType.Default)
        {
            return Get(clockType).SparseDelay(callbackWithCost, context, delay, token);
        }
    }
}