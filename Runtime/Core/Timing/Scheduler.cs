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
    /// 调度器，用于延迟执行任务并控制每次Tick的最大开销，需要自行Tick
    /// </summary>
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public class Scheduler : IDisposable
    {
        private static Lazy<ObjectPoolHub<object>> s_SharedItemPools = new Lazy<ObjectPoolHub<object>>(() => new ObjectPoolHub<object>());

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
        private Handle CreateHandle(ItemBase item, double scheduleTime)
        {
            var handle = new Handle(item, scheduleTime, _sequenceBase);
            unchecked
            {
                _sequenceBase++;
            }
            _scheduledSet.Add(handle);
            return handle;
        }

        public Handle Delay(Action callback, double delay)
        {
            var item = RentItem<ItemNoCost>();
            item.Action = callback;
            return CreateHandle(item, _clock.Now + delay);
        }

        public Handle Delay<T>(Action<T> callback, T context, double delay)
        {
            var item = RentItem<ItemNoCost<T>>();
            item.Action = callback;
            item.Context = context;
            return CreateHandle(item, _clock.Now + delay);
        }

        public Handle Delay(Func<float> callbackWithCost, double delay)
        {
            var item = RentItem<Item>();
            item.Action = callbackWithCost;
            return CreateHandle(item, _clock.Now + delay);

        }

        public Handle Delay<T>(Func<T, float> callbackWithCost, T context, double delay)
        {
            var item = RentItem<Item<T>>();
            item.Action = callbackWithCost;
            item.Context = context;
            return CreateHandle(item, _clock.Now + delay);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Tick()
        {
            var now = _clock.Now;
            if (_lastTickTime == now)
            {
                return;
            }
            _lastTickTime = now;
            float curCost = 0f;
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

        #region struct and classes
        private class HandleComparer : IComparer<Handle>
        {
            public static readonly HandleComparer Instance = new HandleComparer();
            public int Compare(Handle x, Handle y)
            {
                if (x.ScheduleTime < y.ScheduleTime) return -1;
                if (x.ScheduleTime > y.ScheduleTime) return 1;
                return x.Sequence.CompareTo(y.Sequence);
            }
        }

        public struct Handle : IDisposable
        {
            private readonly int _version;
            private readonly double _scheduleTime;
            private readonly uint _sequence;
            private ItemBase _item;

            public double ScheduleTime => _scheduleTime;
            public uint Sequence => _sequence;
            public bool IsValid => _item != null && _item.Version == _version;

            public Handle(ItemBase item, double scheduleTime, uint sequence)
            {
                _item = item;
                _version = item.Version;
                _scheduleTime = scheduleTime;
                _sequence = sequence;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal float Invoke()
            {
                return _item.InvokeAndReturnCost();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose()
            {
                if (_item != null && _item.Version == _version)
                {
                    _item.Release();
                }
                _item = null;
            }
        }

        private class ItemNoCost<T> : ItemBase
        {
            public Action<T> Action;
            public T Context;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public override float InvokeAndReturnCost()
            {
                Action?.Invoke(Context);
                return 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
                Context = default;
            }
        }

        private class ItemNoCost : ItemBase
        {
            public Action Action;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public override float InvokeAndReturnCost()
            {
                Action?.Invoke();
                return 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
            }
        }

        private class Item<T> : ItemBase
        {
            public T Context;
            public Func<T, float> Action;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public override float InvokeAndReturnCost()
            {
                return Action?.Invoke(Context) ?? 0f;
            }

            protected override void OnRelease()
            {
                Context = default;
                Action = null;
            }
        }

        private class Item : ItemBase
        {
            public Func<float> Action;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public override float InvokeAndReturnCost()
            {
                return Action?.Invoke() ?? 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
            }

        }

        public abstract class ItemBase : IPoolHolder
        {
            protected IObjectPool _pool;
            public int Version { get; protected set; } = 0;

            public abstract float InvokeAndReturnCost();
            protected abstract void OnRelease();

            public virtual void Release()
            {
                Version++;
                OnRelease();
                if (_pool != null && !_pool.IsDisposed)
                {
                    _pool.Return(this);
                }
            }

            public void BindPool(IObjectPool pool, object rentedObject)
            {
                _pool = pool;
            }
        }
        #endregion
    }
}