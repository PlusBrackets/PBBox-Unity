/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace PBBox.Core.Timing
{
    // 密集调度的延迟任务，适用于短时且频繁集中的情况，数量较多时可能导致单tick消耗过高
    public sealed partial class Scheduler
    {
        private UntilHandle[] _pendingUntilTasks;
        private int _pendingUntilTaskCount = 0;

        /// <summary>
        /// 延迟的总消耗限制，超过该值将跳过剩余任务，留到下一tick处理
        /// </summary>
        public float TotalCost_Until { get; set; } = float.PositiveInfinity;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void DisposeAndRemoveUntilTask(UntilHandle untilTask, int index)
        {
            untilTask.Dispose();
            _pendingUntilTasks[index] = _pendingUntilTasks[_pendingUntilTaskCount - 1];
            _pendingUntilTasks[_pendingUntilTaskCount - 1] = default;
            _pendingUntilTaskCount--;
        }

        partial void TickUntilTasks()
        {
            float curCost = .0f;
            int index = 0;
            for (; index < _pendingUntilTaskCount && curCost < TotalCost_Until; index++)
            {
                var untilTask = _pendingUntilTasks[index];
                if (untilTask.CancellationToken.IsCancellationRequested || !untilTask.IsValid)
                {
                    DisposeAndRemoveUntilTask(untilTask, index);
                    index--;
                }
                else
                {
                    try
                    {
                        if (untilTask.IsConditionMet() == false)
                        {
                            continue;
                        }
                        if (untilTask.IsValid)
                        {
                            curCost += untilTask.Invoke();
                        }
                    }
                    catch
                    {
                        DisposeAndRemoveUntilTask(untilTask, index);
                        index--;
                        throw;
                    }
                    DisposeAndRemoveUntilTask(untilTask, index);
                    index--;
                }
            }
            if (curCost >= TotalCost_Until && index < _pendingUntilTaskCount)
            {
                Log.Debug($"Total cost[{TotalCost_Until}] exceeded while processing until tasks. Remaining [{_pendingUntilTaskCount - index}] tasks will be processed later.", "Scheduler", Log.PBBoxLoggerName);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private UntilHandle CreateAndStoreUntilHandle(ScheduleTaskBase task)
        {
            UntilHandle handle = new UntilHandle(task);
            if (_pendingUntilTaskCount >= _pendingUntilTasks.Length)
            {
                Array.Resize(ref _pendingUntilTasks, Math.Min(_pendingUntilTasks.Length * 2, _pendingUntilTasks.Length + 2048));
            }
            _pendingUntilTasks[_pendingUntilTaskCount++] = handle;
            return handle;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private UntilHandle CreateAndStoreUntilHandle(ScheduleTaskBase task, CancellationToken token)
        {
            UntilHandle handle = new UntilHandle(task, token);
            if (_pendingUntilTaskCount >= _pendingUntilTasks.Length)
            {
                Array.Resize(ref _pendingUntilTasks, Math.Min(_pendingUntilTasks.Length * 2, _pendingUntilTasks.Length + 2048));
            }
            _pendingUntilTasks[_pendingUntilTaskCount++] = handle;
            return handle;
        }

        public ScheduleHandle Until(Func<bool> predicate, Action callback = null)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            var task = NoCostTask.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callback;
            CreateAndStoreUntilHandle(task);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Until(Func<bool> predicate, CancellationToken token, Action callback = null)
        {
            
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before Until started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = NoCostTask.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callback;
            CreateAndStoreUntilHandle(task, token);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Until<T>(Func<T, bool> predicate, T context, Action<T> callback = null)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            var task = NoCostTask<T>.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callback;
            task.Context = context;
            CreateAndStoreUntilHandle(task);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Until<T>(Func<T, bool> predicate, T context, CancellationToken token, Action<T> callback = null)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before Until started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = NoCostTask<T>.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callback;
            task.Context = context;
            CreateAndStoreUntilHandle(task, token);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Until(Func<bool> predicate, Func<float> callbackWithCost)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            var task = CostTask.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callbackWithCost;
            CreateAndStoreUntilHandle(task);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Until(Func<bool> predicate, Func<float> callbackWithCost, CancellationToken token)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before Until started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = CostTask.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callbackWithCost;
            CreateAndStoreUntilHandle(task, token);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Until<T>(Func<T, bool> predicate, T context, Func<T, float> callbackWithCost)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            var task = CostTask<T>.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callbackWithCost;
            task.Context = context;
            CreateAndStoreUntilHandle(task);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Until<T>(Func<T, bool> predicate, T context, Func<T, float> callbackWithCost, CancellationToken token)
        {
            if (predicate == null)
            {
                throw new ArgumentNullException(nameof(predicate));
            }
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before Until started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = CostTask<T>.SharedPool.Rent();
            task.Condition = predicate;
            task.Action = callbackWithCost;
            task.Context = context;
            CreateAndStoreUntilHandle(task, token);
            return new ScheduleHandle(task);
        }

        private struct UntilHandle : IDisposable
        {
            private ScheduleTaskBase _task;
            private readonly int _version;
            internal CancellationToken CancellationToken;

            public bool IsValid => _task != null && _task.Version == _version;

            internal UntilHandle(ScheduleTaskBase task)
            {
                _task = task;
                _version = task.Version;
                CancellationToken = default;
            }

            internal UntilHandle(ScheduleTaskBase task, CancellationToken cancellationToken)
            {
                _task = task;
                _version = task.Version;
                CancellationToken = cancellationToken;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsConditionMet()
            {
                return _task.IsConditionMet();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public float Invoke()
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
                CancellationToken = default;
            }
        }
    }
}