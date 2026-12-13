/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using PBBox.Core.Pooling;

namespace PBBox.Core.Timing
{
    public sealed partial class Scheduler
    {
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

        private class NoCostTask<T> : TaskBase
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

        private class NoCostTask : TaskBase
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

        private class CostTask<T> : TaskBase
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

        private class CostTask : TaskBase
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

        private class EmptyTask : TaskBase
        {
            protected override float OnInvokeAndReturnCost() => 0f;

            protected override void OnRelease() { }
        }

        public abstract class TaskBase : IPoolHolder
        {
            protected IObjectPool _pool;
            public int Version { get; protected set; } = 0;
            private SlimTaskCompletionSource<bool> _tcs;
            private CancellationTokenRegistration? _cancellationTokenRegistration;
            private int _tokenVersion;

            public SlimTaskHandle<bool> GetSlimTaskHandle()
            {
                _tcs ??= SlimTaskCompletionSource<bool>.Rent().OnResultConsumed(OnResultConsumed);
                return _tcs.GetSlimTask();
            }

            public SlimTaskHandle<bool> GetSlimTaskHandle(CancellationToken token)
            {
                _tcs ??= SlimTaskCompletionSource<bool>.Rent().OnResultConsumed(OnResultConsumed);
                var handle = _tcs.GetSlimTask();
                if (token.IsCancellationRequested)
                {
                    Release();
                }
                else if (token.CanBeCanceled)
                {
                    _tokenVersion = Version;
                    _cancellationTokenRegistration = token.Register(ReleaseByCancellationToken);
                }
                return handle;
            }

            private void OnResultConsumed(SlimTaskCompletionSource<bool> tcs)
            {
                SlimTaskCompletionSource<bool>.Return(_tcs);
                _tcs = null;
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
                if (_tokenVersion == Version)
                {
                    Release();
                }
                else
                {
                    var registration = _cancellationTokenRegistration;
                    _cancellationTokenRegistration = null;
                    registration?.Dispose();
                }
            }

            public void Release()
            {
                Version++;
                OnRelease();
                var registration = _cancellationTokenRegistration;
                _cancellationTokenRegistration = null;
                registration?.Dispose();
                if (_tcs != null)
                {
                    _tcs.TrySetResult(false);
                }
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