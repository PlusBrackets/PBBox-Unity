/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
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
            foreach(var handle in _pendingUntilTasks)
            {
                handle.Dispose();
            }
            _pendingUntilTasks = null;
        }


        #region Static Pool
        private static LinkedPoolLite<NoCostTask> s_SharedNoCostTaskPool = CreatePool<NoCostTask>();
        private static LinkedPoolLite<CostTask> s_SharedCostTaskPool = CreatePool<CostTask>();
        private static LinkedPoolLite<EmptyTask> s_SharedEmptyTaskPool = CreatePool<EmptyTask>();
        //? 先使用字典，若发现泛型类型转换的性能瓶颈，可考虑直接将静态共享池放入泛型TaskBase类型里
        private static readonly Dictionary<Type, IObjectPool> s_SharedTaskPoolDict = new Dictionary<Type, IObjectPool>();

        private static LinkedPoolLite<T> CreatePool<T>() where T : ScheduleTaskBase, ILinkedPoolEntry<T>, new()
        {
            return new LinkedPoolLite<T>(CreateTask<T>).SetAutoClearExpried(true);
        }

        private static T CreateTask<T>(IObjectPool pool) where T : ScheduleTaskBase, new()
        {
            var instance = new T();
            instance.BindPool(pool, instance);
            return instance;
        }

        private static NoCostTask RentNoCostTask()
            => s_SharedNoCostTaskPool.Rent();

        private static CostTask RentCostTask()
            => s_SharedCostTaskPool.Rent();
            
        private static EmptyTask RentEmptyTask()
            => s_SharedEmptyTaskPool.Rent();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static NoCostTask<T> RentNoCostTask<T>()
        {
            var type = typeof(NoCostTask<T>);
            if (!s_SharedTaskPoolDict.TryGetValue(type, out var pool))
            {
                pool = new LinkedPoolLite<NoCostTask<T>>(CreateTask<NoCostTask<T>>);
                s_SharedTaskPoolDict[type] = pool;
            }
            return ((LinkedPoolLite<NoCostTask<T>>)pool).Rent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static CostTask<T> RentCostTask<T>()
        {
            var type = typeof(CostTask<T>);
            if (!s_SharedTaskPoolDict.TryGetValue(type, out var pool))
            {
                pool = new LinkedPoolLite<CostTask<T>>(CreateTask<CostTask<T>>);
                s_SharedTaskPoolDict[type] = pool;
            }
            return ((LinkedPoolLite<CostTask<T>>)pool).Rent();
        }
        #endregion

        #region Task Class

        private sealed class NoCostTask<T> : ScheduleTaskBase, ILinkedPoolEntry<NoCostTask<T>>
        {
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

        private sealed class NoCostTask : ScheduleTaskBase, ILinkedPoolEntry<NoCostTask>
        {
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

        private sealed class CostTask<T> : ScheduleTaskBase, ILinkedPoolEntry<CostTask<T>>
        {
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

        private sealed class CostTask : ScheduleTaskBase, ILinkedPoolEntry<CostTask>
        {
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

        private sealed class EmptyTask : ScheduleTaskBase, ILinkedPoolEntry<EmptyTask>
        {
            public EmptyTask Next { get; set; }

            public override bool IsConditionMet() => true;

            protected override float OnInvokeAndReturnCost() => 0f;
            protected override void OnRelease() { }
        }
        #endregion
    }
}