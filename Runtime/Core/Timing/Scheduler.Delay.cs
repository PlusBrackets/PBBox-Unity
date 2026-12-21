/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace PBBox.Core.Timing
{
    // 密集调度的延迟任务，适用于短时且频繁集中的情况
    // 相比稀疏调度，延迟任务的调度和执行开销更低，但在任务量大时可能导致单tick消耗过高
    public sealed partial class Scheduler
    {
        private DelayHandle[] _pendingDelayTasks;
        private DelayHandle[] _tickingDelayTasks;
        private int _pendingDelayTaskCount = 0;

        /// <summary>
        /// 延迟的总消耗限制，超过该值将跳过剩余任务，留到下一tick处理
        /// </summary>
        public float TotalCost_Delay { get; set; } = float.PositiveInfinity;

        private void DisposeAndRemoveDelayTask(DelayHandle delayTask, int index)
        {
            delayTask.Dispose();
            _tickingDelayTasks[index] = _tickingDelayTasks[_pendingDelayTaskCount - 1];
            _tickingDelayTasks[_pendingDelayTaskCount - 1] = default;
            _pendingDelayTaskCount--;
        }

        partial void TickDelayTasks(float delta)
        {
            float curCost = .0f;
            int index = 0;
            var temp = _pendingDelayTasks;
            _pendingDelayTasks = _tickingDelayTasks;
            _tickingDelayTasks = temp;
            int count = _pendingDelayTaskCount;
            _pendingDelayTaskCount = 0;

            for (; index < count; index++)
            {
                var delayTask = _tickingDelayTasks[index];
                if (delayTask.CancellationToken.IsCancellationRequested || !delayTask.IsValid)
                {
                    delayTask.Dispose();
                    _tickingDelayTasks[index] = _tickingDelayTasks[count - 1];
                    _tickingDelayTasks[count - 1] = default;
                    count--;
                    index--;
                }
                else
                {
                    delayTask.Elapsed += delta;
                    if (delayTask.Elapsed < delayTask.Delay || curCost >= TotalCost_Delay) // 继续更新delay时间
                    {
                        _tickingDelayTasks[index] = delayTask;
                        continue;
                    }
                    try
                    {
                        curCost += delayTask.Invoke();
                    }
                    catch
                    {
                        delayTask.Dispose();
                        _tickingDelayTasks[index] = _tickingDelayTasks[count - 1];
                        _tickingDelayTasks[count - 1] = default;
                        count--;
                        index--;
                        SwitchBackDelayTaskList(count);
                        throw;
                    }
                    delayTask.Dispose();
                    _tickingDelayTasks[index] = _tickingDelayTasks[count - 1];
                    _tickingDelayTasks[count - 1] = default;
                    count--;
                    index--;
                }
            }
            if (curCost >= TotalCost_Delay && index < count)
            {
                Log.Debug($"Total cost[{TotalCost_Delay}] exceeded while processing delay tasks. Remaining [{count - index}] tasks will be processed later.", "Scheduler", Log.PBBoxLoggerName);
            }
            SwitchBackDelayTaskList(count);
        }

        private void SwitchBackDelayTaskList(int count)
        {
            if (_pendingDelayTaskCount > 0)
            {
                //将新增的延迟任务放到末尾
                if (_tickingDelayTasks.Length < count + _pendingDelayTaskCount)
                {
                    Array.Resize(ref _tickingDelayTasks, Math.Max(_tickingDelayTasks.Length * 2, _tickingDelayTasks.Length + _pendingDelayTasks.Length));
                }
                Array.Copy(_pendingDelayTasks, 0, _tickingDelayTasks, count, _pendingDelayTaskCount);
                count += _pendingDelayTaskCount;
                Array.Clear(_pendingDelayTasks, 0, _pendingDelayTaskCount);
            }
            var temp = _tickingDelayTasks;
            _tickingDelayTasks = _pendingDelayTasks;
            _pendingDelayTasks = temp;
            _pendingDelayTaskCount = count;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private DelayHandle CreateAndStoreDelayHandle(ScheduleTaskBase task, float delay)
        {
            DelayHandle handle = new DelayHandle(task, delay);
            if (_pendingDelayTaskCount >= _pendingDelayTasks.Length)
            {
                Array.Resize(ref _pendingDelayTasks, Math.Min(_pendingDelayTasks.Length * 2, _pendingDelayTasks.Length + 2048));
            }
            _pendingDelayTasks[_pendingDelayTaskCount++] = handle;
            return handle;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private DelayHandle CreateAndStoreDelayHandle(ScheduleTaskBase task, float delay, CancellationToken token)
        {
            DelayHandle handle = new DelayHandle(task, delay, token);
            if (_pendingDelayTaskCount >= _pendingDelayTasks.Length)
            {
                Array.Resize(ref _pendingDelayTasks, Math.Min(_pendingDelayTasks.Length * 2, _pendingDelayTasks.Length + 2048));
            }
            _pendingDelayTasks[_pendingDelayTaskCount++] = handle;
            return handle;
        }

        public ScheduleHandle Delay(float delay)
        {
            var task = EmptyTask.SharedPool.Rent();
            CreateAndStoreDelayHandle(task, delay);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay(float delay, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = EmptyTask.SharedPool.Rent();
            CreateAndStoreDelayHandle(task, delay, token);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay(float delay, Action callback)
        {
            var task = NoCostTask.SharedPool.Rent();
            task.Action = callback;
            CreateAndStoreDelayHandle(task, delay);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay(float delay, Action callback, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = NoCostTask.SharedPool.Rent();
            task.Action = callback;
            CreateAndStoreDelayHandle(task, delay, token);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay<T>(float delay, Action<T> callback, T context)
        {
            var task = NoCostTask<T>.SharedPool.Rent();
            task.Action = callback;
            task.Context = context;
            CreateAndStoreDelayHandle(task, delay);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay<T>(float delay, Action<T> callback, T context, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = NoCostTask<T>.SharedPool.Rent();
            task.Action = callback;
            task.Context = context;
            CreateAndStoreDelayHandle(task, delay, token);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay(float delay, Func<float> callbackWithCost)
        {
            var task = CostTask.SharedPool.Rent();
            task.Action = callbackWithCost;
            CreateAndStoreDelayHandle(task, delay);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay(float delay, Func<float> callbackWithCost, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = CostTask.SharedPool.Rent();
            task.Action = callbackWithCost;
            CreateAndStoreDelayHandle(task, delay, token);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay<T>(float delay, Func<T, float> callbackWithCost, T context)
        {
            var task = CostTask<T>.SharedPool.Rent();
            task.Action = callbackWithCost;
            task.Context = context;
            CreateAndStoreDelayHandle(task, delay);
            return new ScheduleHandle(task);
        }

        public ScheduleHandle Delay<T>(float delay, Func<T, float> callbackWithCost, T context, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                Log.Warning("Cancellation requested before delay started.", "Scheduler", Log.PBBoxLoggerName);
                return default;
            }
            var task = CostTask<T>.SharedPool.Rent();
            task.Action = callbackWithCost;
            task.Context = context;
            CreateAndStoreDelayHandle(task, delay, token);
            return new ScheduleHandle(task);
        }

        private struct DelayHandle : IDisposable
        {
            private ScheduleTaskBase _task;
            private readonly int _version;
            public readonly float Delay;
            internal float Elapsed;
            internal CancellationToken CancellationToken;

            public bool IsValid => _task != null && _task.Version == _version;

            internal DelayHandle(ScheduleTaskBase task, float delay)
            {
                _task = task;
                _version = task.Version;
                Delay = delay;
                Elapsed = 0;
                CancellationToken = default;
            }

            internal DelayHandle(ScheduleTaskBase task, float delay, CancellationToken cancellationToken)
            {
                _task = task;
                _version = task.Version;
                Delay = delay;
                Elapsed = 0;
                CancellationToken = cancellationToken;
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