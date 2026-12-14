/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Threading;
using PBBox.Core.Pooling;

namespace PBBox.Core.Timing
{
    internal abstract class ScheduleTaskBase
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

        public void RegisterCancel(CancellationToken token)
        {
            if (_cancellationTokenRegistration.HasValue)
            {
                throw new InvalidOperationException("CancellationToken registration already exists.");
            }
            if (token.CanBeCanceled)
            {
                _cancellationTokenRegistration = token.Register(ReleaseByCancellationToken);
                if (token.IsCancellationRequested)
                {
                    ReleaseByCancellationToken();
                }
            }
        }

        protected abstract float OnInvokeAndReturnCost();
        protected abstract void OnRelease();
        public abstract bool IsConditionMet();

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
}