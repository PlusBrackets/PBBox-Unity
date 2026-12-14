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
#if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public sealed partial class Scheduler
    {
        #region Object Pools
//        private static readonly ObjectPool<NoCostTask> s_NoCostTaskPool = new ObjectPool<NoCostTask>(CreateTask<NoCostTask>);
//        private static readonly ObjectPool<CostTask> s_CostTaskPool = new ObjectPool<CostTask>(CreateTask<CostTask>);
//        private static readonly ObjectPool<EmptyTask> s_EmptyTaskPool = new ObjectPool<EmptyTask>(CreateTask<EmptyTask>);
//        private static readonly Dictionary<Type, ObjectPool<TaskBase>> s_TaskBasePools = new Dictionary<Type, ObjectPool<TaskBase>>();
//
//        private static T CreateTask<T>() where T : TaskBase, new()
//            => new T();
//            
//
//        private static NoCostTask RentNoCostTask()
//            => s_NoCostTaskPool.Rent();
//        private static CostTask RentCostTask()
//            => s_CostTaskPool.Rent();
//        private static EmptyTask RentEmptyTask()
//            => s_EmptyTaskPool.Rent();
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        private static NoCostTask<T> RentNoCostTask<T>()
//        {
//            var type = typeof(NoCostTask<T>);
//            if (!s_TaskBasePools.TryGetValue(type, out var pool))
//            {
//                pool = new ObjectPool<TaskBase>(CreateTask<NoCostTask<T>>);
//                s_TaskBasePools[type] = pool;
//            }
//            return (NoCostTask<T>)pool.Rent();
//        }
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        private static CostTask<T> RentCostTask<T>()
//        {
//            var type = typeof(CostTask<T>);
//            if (!s_TaskBasePools.TryGetValue(type, out var pool))
//            {
//                pool = new ObjectPool<TaskBase>(CreateTask<CostTask<T>>);
//                s_TaskBasePools[type] = pool;
//            }
//            return (CostTask<T>)pool.Rent();
//        }
        #endregion

        #region Linked Pool
        private static readonly LinkedPoolLite<TaskBase> s_NoCostTaskPool = new LinkedPoolLite<TaskBase>(CreateTask<NoCostTask>);
        private static readonly LinkedPoolLite<TaskBase> s_CostTaskPool = new LinkedPoolLite<TaskBase>(CreateTask<CostTask>);
        private static readonly LinkedPoolLite<TaskBase> s_EmptyTaskPool = new LinkedPoolLite<TaskBase>(CreateTask<EmptyTask>);
        private static readonly Dictionary<Type, LinkedPoolLite<TaskBase>> s_TaskBasePools = new Dictionary<Type, LinkedPoolLite<TaskBase>>();

        private static T CreateTask<T>(LinkedPoolLite<TaskBase> pool) where T : TaskBase, new()
        {
            var instance = new T();
            instance.BindPool(pool, instance);
            return instance;
        }
            

        private static NoCostTask RentNoCostTask()
            => (NoCostTask)s_NoCostTaskPool.Rent();
        private static CostTask RentCostTask()
            => (CostTask)s_CostTaskPool.Rent();
        private static EmptyTask RentEmptyTask()
            => (EmptyTask)s_EmptyTaskPool.Rent();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static NoCostTask<T> RentNoCostTask<T>()
        {
            var type = typeof(NoCostTask<T>);
            if (!s_TaskBasePools.TryGetValue(type, out var pool))
            {
                pool = new LinkedPoolLite<TaskBase>(CreateTask<NoCostTask<T>>);
                s_TaskBasePools[type] = pool;
            }
            return (NoCostTask<T>)pool.Rent();
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static CostTask<T> RentCostTask<T>()
        {
            var type = typeof(CostTask<T>);
            if (!s_TaskBasePools.TryGetValue(type, out var pool))
            {
                pool = new LinkedPoolLite<TaskBase>(CreateTask<CostTask<T>>);
                s_TaskBasePools[type] = pool;
            }
            return (CostTask<T>)pool.Rent();
        }
        #endregion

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
            private TaskBase _item;
            private readonly int _version;
            public readonly double ScheduleTime;
            public readonly uint Sequence;
            public readonly float Delay;
            internal float Elapsed;
            internal CancellationToken CancellationToken;

            public bool IsValid => _item != null && _item.Version == _version;

            public Handle(TaskBase item, double scheduleTime, uint sequence)
            {
                _item = item;
                _version = item.Version;
                ScheduleTime = scheduleTime;
                Sequence = sequence;
                Delay = 0;
                Elapsed = 0f;
            }

            public Handle(TaskBase item, float delay)
            {
                _item = item;
                _version = item.Version;
                ScheduleTime = 0;
                Sequence = 0;
                Delay = delay;
                Elapsed = 0f;
            }

            public SlimTaskHandle<bool> AsSlimTask()
                => IsValid ? _item.GetSlimTaskHandle() : throw new InvalidOperationException("Handle is not valid.");

            public SlimTaskHandle<bool> AsSlimTask(CancellationToken token)
                => IsValid ? _item.GetSlimTaskHandle(token) : throw new InvalidOperationException("Handle is not valid.");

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
                CancellationToken = default;
            }
        }

        private sealed partial class NoCostTask<T> : TaskBase
        {
            public Action<T> Action;
            public T Context;

            protected override float OnInvokeAndReturnCost()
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

        private sealed class NoCostTask : TaskBase
        {
            public Action Action;

            protected override float OnInvokeAndReturnCost()
            {
                Action?.Invoke();
                return 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
            }
        }

        private sealed partial class CostTask<T> : TaskBase
        {
            public T Context;
            public Func<T, float> Action;

            protected override float OnInvokeAndReturnCost()
            {
                return Action?.Invoke(Context) ?? 0f;
            }

            protected override void OnRelease()
            {
                Context = default;
                Action = null;
            }
        }

        private sealed class CostTask : TaskBase
        {
            public Func<float> Action;

            protected override float OnInvokeAndReturnCost()
            {
                return Action?.Invoke() ?? 0f;
            }

            protected override void OnRelease()
            {
                Action = null;
            }

        }

        private sealed class EmptyTask : TaskBase
        {

            protected override float OnInvokeAndReturnCost() => 0f;

            protected override void OnRelease() { }
        }
        
        public abstract class TaskBase : LinkedPoolEntry<TaskBase>, IPoolHolder
        {
            protected IObjectPool _pool;
            public int Version { get; protected set; } = 0;
            private SlimTaskCompletionSource<bool> _tcs;
            private int _tcsVersion;
            private CancellationTokenRegistration? _cancellationTokenRegistration;

            public SlimTaskHandle<bool> GetSlimTaskHandle()
            {
                if (_tcs == null || _tcs.Version != _tcsVersion)
                {
                    _tcs = SlimTaskCompletionSource<bool>.Rent(true);
                    _tcsVersion = _tcs.Version;
                }
                return _tcs.GetSlimTask();
            }

            public SlimTaskHandle<bool> GetSlimTaskHandle(CancellationToken token)
            {
                if (_cancellationTokenRegistration.HasValue)
                {
                    throw new InvalidOperationException("CancellationToken registration already exists.");
                }
                if (_tcs == null || _tcs.Version != _tcsVersion)
                {
                    _tcs = SlimTaskCompletionSource<bool>.Rent(true);
                    _tcsVersion = _tcs.Version;
                }
                var handle = _tcs.GetSlimTask();
                if (token.IsCancellationRequested)
                {
                    Release();
                }
                else if (token.CanBeCanceled)
                {
                    _cancellationTokenRegistration = token.Register(ReleaseByCancellationToken);
                }
                return handle;
            }

            protected abstract float OnInvokeAndReturnCost();
            protected abstract void OnRelease();

            public float InvokeAndReturnCost()
            {
                float cost = OnInvokeAndReturnCost();
                if (_tcs != null)
                {
                    _tcs.TrySetResult(true);
                }
                return cost;
            }

            private void ReleaseByCancellationToken()
            {
                if (!_cancellationTokenRegistration.HasValue)
                {
                    return;
                }
                _cancellationTokenRegistration?.Dispose();
                _cancellationTokenRegistration = null;
                Release();
            }

            public void Release()
            {
                Version++;
                _cancellationTokenRegistration?.Dispose();
                _cancellationTokenRegistration = null;
                OnRelease();
                if (_tcs != null)
                {
                    _tcs.TrySetResult(false);
                }
                _tcs = null;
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