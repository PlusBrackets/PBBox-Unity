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
    /// 调度器，用于延迟执行任务并控制每次Tick的最大开销，需要自行Tick
    /// </summary>
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public sealed partial class Scheduler : IDisposable
    {
        private static Lazy<ObjectPoolHub<object>> s_SharedItemPools = new Lazy<ObjectPoolHub<object>>(() => new ObjectPoolHub<object>());

        private Handle[] _pendingTasks = new Handle[128];
        private int _pendingTaskCount = 0;

        private IPoolHub<object> _itemPools;
        private readonly IClock _clock;
        private double _lastTickTime = float.PositiveInfinity;
        private uint _sequenceBase = 0;
        //TODO 等unity支持core clr后用PriorityQueue代替
        private SortedSet<Handle> _scheduledSet = new SortedSet<Handle>(HandleComparer.Instance);
        public float CostPerTick { get; set; } = float.PositiveInfinity;
        public IClock Clock => _clock;
        public bool IsDisposed { get; private set; } = false;

        public Scheduler(IClock clock, float costPerTick = float.PositiveInfinity)
        {
            _clock = clock ?? Clocks.StopwatchCached;
            CostPerTick = costPerTick;
            _lastTickTime = _clock.Now;
        }

        public Scheduler SetItemPoolHub(IPoolHub<object> itemPools)
        {
            _itemPools = itemPools;
            return this;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private T RentItem<T>() where T : class, new()
        {
            return (_itemPools ?? s_SharedItemPools.Value).RentGeneric<T, Type>(typeof(T));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Handle CreateHandle(TaskBase item, double scheduleTime)
        {
            var handle = new Handle(item, scheduleTime, _sequenceBase);
            unchecked
            {
                _sequenceBase++;
            }
            _scheduledSet.Add(handle);
            return handle;
        }

        public SlimTaskHandle<bool> Delay(double delay)
        {
            var item = RentItem<EmptyTask>();
            if (delay > 10)
            {
                return CreateHandle(item, _clock.Now + delay).AsSlimTask();
            }
            else
            {   
                Handle handle = new Handle(item, (float)delay);
                if (_pendingTaskCount >= _pendingTasks.Length)
                {
                    Array.Resize(ref _pendingTasks, Math.Min(_pendingTasks.Length * 2, _pendingTasks.Length + 2048));
                }
                _pendingTasks[_pendingTaskCount++] = handle;
                return handle.AsSlimTask();
            }
        }

        public SlimTaskHandle<bool> Delay(double delay, CancellationToken token)
        {
            var item = RentItem<EmptyTask>();
            if (delay > 10)
            {
                return CreateHandle(item, _clock.Now + delay).AsSlimTask(token);
            }
            else
            {
                Handle handle = new Handle(item, (float)delay);
                if (_pendingTaskCount >= _pendingTasks.Length)
                {
                    Array.Resize(ref _pendingTasks, Math.Min(_pendingTasks.Length * 2, _pendingTasks.Length + 2048));
                }
                handle.CancellationToken = token;
                _pendingTasks[_pendingTaskCount++] = handle;
                return handle.AsSlimTask();
            }
        }

        public SlimTaskHandle<bool> Delay(double delay, out Handle handle)
        {
            var item = RentItem<EmptyTask>();
            handle = CreateHandle(item, _clock.Now + delay);
            return handle.AsSlimTask();
        }

        public SlimTaskHandle<bool> Delay(double delay, out Handle handle, CancellationToken token)
        {
            var item = RentItem<EmptyTask>();
            handle = CreateHandle(item, _clock.Now + delay);
            return handle.AsSlimTask(token);
        }

        public Handle Delay(Action callback, double delay)
        {
            var item = RentItem<NoCostTask>();
            item.Action = callback;
            return CreateHandle(item, _clock.Now + delay);
        }

        public Handle Delay<T>(Action<T> callback, T context, double delay)
        {
            var item = RentItem<NoCostTask<T>>();
            item.Action = callback;
            item.Context = context;
            return CreateHandle(item, _clock.Now + delay);
        }

        public Handle Delay(Func<float> callbackWithCost, double delay)
        {
            var item = RentItem<CostTask>();
            item.Action = callbackWithCost;
            return CreateHandle(item, _clock.Now + delay);

        }

        public Handle Delay<T>(Func<T, float> callbackWithCost, T context, double delay)
        {
            var item = RentItem<CostTask<T>>();
            item.Action = callbackWithCost;
            item.Context = context;
            return CreateHandle(item, _clock.Now + delay);
        }

        public void Tick()
        {
            var now = _clock.Now;
            if (_lastTickTime == now)
            {
                return;
            }
            float delta = (float)(now - _lastTickTime);
            _lastTickTime = now;
            float curCost = 0f;
            for (int i = 0; i < _pendingTaskCount && curCost < CostPerTick; i++)
            {
                var handle = _pendingTasks[i];
                if (handle.CancellationToken.IsCancellationRequested)
                {
                    handle.Dispose();
                }
                if (handle.IsValid)
                {
                    handle.Elapsed += delta;
                    if (handle.Elapsed < handle.Delay)
                    {
                        _pendingTasks[i] = handle;
                        continue;
                    }
                    try
                    {
                        curCost += handle.Invoke();
                    }
                    finally
                    {
                        handle.Dispose();
                        _pendingTasks[i] = _pendingTasks[_pendingTaskCount - 1];
                        _pendingTasks[_pendingTaskCount - 1] = default;
                        _pendingTaskCount--;
                        i--;
                    }
                }
                else
                {
                    _pendingTasks[i] = _pendingTasks[_pendingTaskCount - 1];
                    _pendingTasks[_pendingTaskCount - 1] = default;
                    _pendingTaskCount--;
                    i--;
                }
            }
            while (_scheduledSet.Count > 0 && curCost < CostPerTick)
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
            _itemPools = null;
        }

    }
}