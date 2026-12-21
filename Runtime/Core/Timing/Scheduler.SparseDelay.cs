/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace PBBox.Core.Timing
{
    // 稀疏调度的延迟任务，适用于长时且分散的情况
    // 相比密集调度，调度和执行开销略高，但在任务量大时更能平滑单tick消耗，但如果同一tick集中出现大量完成的任务，可能比密集调度更耗时
    public sealed partial class Scheduler
    {
        private uint _sequenceBase = 0;
        //TODO 等unity支持core clr后用PriorityQueue代替
        private SortedSet<SparseHandle> _scheduledSet = new SortedSet<SparseHandle>(HandleComparer.Instance);

        /// <summary>
        /// 稀疏延迟的总消耗限制，超过该值将跳过剩余任务，留到下一tick处理
        /// </summary>
        public float TotalCost_SparseDelay { get; set; } = float.PositiveInfinity;
        
        partial void TickSparseDelayTasks(double now)
        {
            float curCost = .0f;
            while (_scheduledSet.Count > 0 && curCost < TotalCost_SparseDelay)
            {
                var handle = _scheduledSet.Min;
                if (handle.ScheduleTime > now)
                {
                    break;
                }
                _scheduledSet.Remove(handle);
                if (handle.IsValid)
                {
                    try
                    {
                        curCost += handle.Invoke();
                    }
                    finally
                    {
                        handle.Dispose();
                    }
                }
            }
            if (curCost >= TotalCost_SparseDelay && _scheduledSet.Count > 0)
            {
                Log.Debug($"Total cost[{TotalCost_SparseDelay}] exceeded while processing sparse delay tasks. Remaining [{_scheduledSet.Count}] tasks will be processed later.", "Scheduler", Log.PBBoxLoggerName);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private SparseHandle CreateAndStoreSparseHandle(ScheduleTaskBase task, double scheduleTime)
        {
            var handle = new SparseHandle(task, scheduleTime, _sequenceBase);
            unchecked
            {
                _sequenceBase++;
            }
            _scheduledSet.Add(handle);
            return handle;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private SparseHandle CreateAndStoreSparseHandle(ScheduleTaskBase task, double scheduleTime, CancellationToken token)
        {
            var handle = new SparseHandle(task, scheduleTime, _sequenceBase, token);
            unchecked
            {
                _sequenceBase++;
            }
            _scheduledSet.Add(handle);
            return handle;
        }
        
        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay(double delay)
        {
            var task = EmptyTask.SharedPool.Rent();
            CreateAndStoreSparseHandle(task, _clock.Now + delay);
            return new ScheduleHandle(task);
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay(double delay, CancellationToken token)
        {
            if(token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before sparse delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = EmptyTask.SharedPool.Rent();
            var handle = new ScheduleHandle(task);
            CreateAndStoreSparseHandle(task, _clock.Now + delay, token);
            return handle;
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay(Action callback, double delay)
        {
            var task = NoCostTask.SharedPool.Rent();
            task.Action = callback;
            CreateAndStoreSparseHandle(task, _clock.Now + delay);
            return new ScheduleHandle(task);
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay(Action callback, double delay, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before sparse delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = NoCostTask.SharedPool.Rent();
            task.Action = callback;
            var handle = new ScheduleHandle(task);
            CreateAndStoreSparseHandle(task, _clock.Now + delay, token);
            return handle;
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay<T>(Action<T> callback, T context, double delay)
        {
            var task = NoCostTask<T>.SharedPool.Rent();
            task.Action = callback;
            task.Context = context;
            CreateAndStoreSparseHandle(task, _clock.Now + delay);
            return new ScheduleHandle(task);
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay<T>(Action<T> callback, T context, double delay, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before sparse delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = NoCostTask<T>.SharedPool.Rent();
            task.Action = callback;
            task.Context = context;
            var handle = new ScheduleHandle(task);
            CreateAndStoreSparseHandle(task, _clock.Now + delay, token);
            return handle;
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay(Func<float> callbackWithCost, double delay)
        {
            var task = CostTask.SharedPool.Rent();
            task.Action = callbackWithCost;
            CreateAndStoreSparseHandle(task, _clock.Now + delay);
            return new ScheduleHandle(task);

        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay(Func<float> callbackWithCost, double delay, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before sparse delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = CostTask.SharedPool.Rent();
            task.Action = callbackWithCost;
            var handle = new ScheduleHandle(task);
            CreateAndStoreSparseHandle(task, _clock.Now + delay, token);
            return handle;
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay<T>(Func<T, float> callbackWithCost, T context, double delay)
        {
            var task = CostTask<T>.SharedPool.Rent();
            task.Action = callbackWithCost;
            task.Context = context;
            CreateAndStoreSparseHandle(task, _clock.Now + delay);
            return new ScheduleHandle(task);
        }

        /// <summary>
        /// O(Log n)的增删，O(1)的tick访问，适用于稀疏调度的延迟任务。
        /// </summary>
        public ScheduleHandle SparseDelay<T>(Func<T, float> callbackWithCost, T context, double delay, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before sparse delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = CostTask<T>.SharedPool.Rent();
            task.Action = callbackWithCost;
            task.Context = context;
            var handle = new ScheduleHandle(task);
            CreateAndStoreSparseHandle(task, _clock.Now + delay, token);
            return handle;
        }

        private class HandleComparer : IComparer<SparseHandle>
        {
            public static readonly HandleComparer Instance = new HandleComparer();
            public int Compare(SparseHandle x, SparseHandle y)
            {
                if (x.ScheduleTime < y.ScheduleTime) return -1;
                if (x.ScheduleTime > y.ScheduleTime) return 1;
                return x.Sequence.CompareTo(y.Sequence);
            }
        }

        private struct SparseHandle : IDisposable
        {
            private ScheduleTaskBase _task;
            private readonly int _version;
            public readonly double ScheduleTime;
            public readonly uint Sequence;

            public bool IsValid => _task != null && _task.Version == _version;

            internal SparseHandle(ScheduleTaskBase task, double scheduleTime, uint sequence)
            {
                _task = task;
                _version = task.Version;
                ScheduleTime = scheduleTime;
                Sequence = sequence;
            }

            internal SparseHandle(ScheduleTaskBase task, double scheduleTime, uint sequence, CancellationToken token)
            {
                _task = task;
                _version = task.Version;
                ScheduleTime = scheduleTime;
                Sequence = sequence;
                _task.RegisterCancel(token);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal float Invoke()
            {
                return _task.InvokeAndReturnCost();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose()
            {
                if (_task != null && _task.Version == _version)
                {
                    _task.Release();
                }
                _task = null;
            }
        }

    }
}