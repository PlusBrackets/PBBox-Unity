/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Core.Pooling;

#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PBBox.Core.Timing
{
    /// <summary>
    /// 调度器，用于延迟执行任务并控制每次Tick的最大开销，实例需要自行Tick
    /// </summary>
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public sealed partial class Scheduler : IDisposable
    {
        private readonly IClock _clock;
        private double _lastTickTime = float.PositiveInfinity;

        public IClock Clock => _clock;
        public bool IsDisposed { get; private set; } = false;

        public Scheduler(IClock clock, int delayBufferCapacity = 64, int untilBufferCapacity = 32)
        {
            _clock = clock ?? Clocks.StopwatchCached;
            _pendingDelayTasks = new DelayHandle[delayBufferCapacity];
            _pendingUntilTasks = new UntilHandle[untilBufferCapacity];
            _tickingDelayTasks = new DelayHandle[12];
            _lastTickTime = _clock.Now;
        }

        partial void TickDelayTasks(float delta);
        partial void TickSparseDelayTasks(double now);
        partial void TickUntilTasks();


        public void Tick()
        {
            var now = _clock.Now;
            float delta = (float)(now - _lastTickTime);
            _lastTickTime = now;
            TickDelayTasks(delta);
            TickSparseDelayTasks(now);
            TickUntilTasks();
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            foreach (var handle in _scheduledSet)
            {
                handle.Dispose();
            }
            _scheduledSet = null;
            foreach (var handle in _pendingDelayTasks)
            {
                handle.Dispose();
            }
            _pendingDelayTasks = null;
            foreach (var handle in _pendingUntilTasks)
            {
                handle.Dispose();
            }
            _pendingUntilTasks = null;
        }

        #region Task Class

        private static T CreateTask<T>(IObjectPool pool) where T : ScheduleTaskBase, new()
        {
            var instance = new T();
            instance.BindPool(pool, instance);
            return instance;
        }

        private sealed partial class NoCostTask<T> : ScheduleTaskBase, ILinkedPoolEntry<NoCostTask<T>>
        {
            public static LinkedPoolLite<NoCostTask<T>> SharedPool { get; private set; }
                = new LinkedPoolLite<NoCostTask<T>>(CreateTask<NoCostTask<T>>).SetAutoClearExpried(true);
            public NoCostTask<T> Next { get; set; }
            public Func<T, bool> Condition;
            public Action<T> Action;
            public T Context;

            public override bool IsConditionMet() => Condition.Invoke(Context);

            protected override float OnInvokeAndReturnCost()
            {
                Action?.Invoke(Context);
                return 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
                Context = default;
                Condition = null;
            }
        }

        private sealed partial class NoCostTask : ScheduleTaskBase, ILinkedPoolEntry<NoCostTask>
        {
            public static LinkedPoolLite<NoCostTask> SharedPool { get; private set; }
                = new LinkedPoolLite<NoCostTask>(CreateTask<NoCostTask>).SetAutoClearExpried(true);

            public NoCostTask Next { get; set; }
            public Func<bool> Condition;
            public Action Action;

            public override bool IsConditionMet() => Condition.Invoke();

            protected override float OnInvokeAndReturnCost()
            {
                Action?.Invoke();
                return 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
                Condition = null;
            }
        }

        private sealed partial class CostTask<T> : ScheduleTaskBase, ILinkedPoolEntry<CostTask<T>>
        {
            public static LinkedPoolLite<CostTask<T>> SharedPool { get; private set; }
                = new LinkedPoolLite<CostTask<T>>(CreateTask<CostTask<T>>).SetAutoClearExpried(true);

            public CostTask<T> Next { get; set; }
            public T Context;
            public Func<T, bool> Condition;
            public Func<T, float> Action;

            public override bool IsConditionMet() => Condition.Invoke(Context);

            protected override float OnInvokeAndReturnCost()
            {
                return Action?.Invoke(Context) ?? 0f;
            }

            protected override void OnRelease()
            {
                Context = default;
                Action = null;
                Condition = null;
            }
        }

        private sealed partial class CostTask : ScheduleTaskBase, ILinkedPoolEntry<CostTask>
        {
            public static LinkedPoolLite<CostTask> SharedPool { get; private set; }
                = new LinkedPoolLite<CostTask>(CreateTask<CostTask>).SetAutoClearExpried(true);

            public CostTask Next { get; set; }
            public Func<bool> Condition;
            public Func<float> Action;

            public override bool IsConditionMet() => Condition.Invoke();

            protected override float OnInvokeAndReturnCost()
            {
                return Action?.Invoke() ?? 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
                Condition = null;
            }

        }

        private sealed partial class EmptyTask : ScheduleTaskBase, ILinkedPoolEntry<EmptyTask>
        {
            public static LinkedPoolLite<EmptyTask> SharedPool { get; private set; }
                = new LinkedPoolLite<EmptyTask>(CreateTask<EmptyTask>).SetAutoClearExpried(true);
            public EmptyTask Next { get; set; }

            public override bool IsConditionMet() => true;

            protected override float OnInvokeAndReturnCost() => 0f;
            protected override void OnRelease() { }
        }
        #endregion
    }
}