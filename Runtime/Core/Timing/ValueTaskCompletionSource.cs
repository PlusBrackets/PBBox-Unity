/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
using PBBox.Core.Pooling;

namespace PBBox.Core.Timing
{
    public sealed class ValueTaskCompletionSource<T> : IValueTaskSource<T>
    {
        private static ObjectPool<ValueTaskCompletionSource<T>> s_SharedPool = new ObjectPool<ValueTaskCompletionSource<T>>(() => new ValueTaskCompletionSource<T>()).SetAutoClearExpried(true);
        // 泛型 core 必须给一个类型参数；bool 是最轻量的占位
        private ManualResetValueTaskSourceCore<T> _core = new();
        private TaskCompletionSource<T> _tcs;          // 非泛型，延迟创建
        private bool _firstIssued;
        private bool _completed;
        private T _result;
        private Exception _error;
        private ObjectPool<ValueTaskCompletionSource<T>> _pool;
        private short _version;

        public short Version => _core.Version;
        public short PooledVersion { get; private set; }
        private Action<ValueTaskCompletionSource<T>> _returnAction;

        public static ValueTaskCompletionSource<T> Rent()
        {
            var instance = s_SharedPool.Rent();
            instance.Reset();
            instance._pool = s_SharedPool;
            return instance;
        }

        /// <summary>
        /// 设置对象返回池时的回调动作，返回后会清空。
        /// </summary>
        /// <param name="returnAction"></param>
        public void SetReturnAction(Action<ValueTaskCompletionSource<T>> returnAction)
        {
            _returnAction = returnAction;
        }

        public void Reset()
        {
            unchecked
            {
                PooledVersion++;
            }
            _firstIssued = true;
            _returnAction = null;
            _completed = false;
            _error = null;
            _tcs = null;
            _result = default;
            _core.Reset();
            _version = _core.Version;
        }

        public ValueTask<T> GetValueTask()
        {
            if (_firstIssued)
            {
                _firstIssued = false;
                return new ValueTask<T>(this, _core.Version);
            }
            _tcs ??= new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (_completed)
            {
                if (_error != null)
                {
                    _tcs.TrySetException(_error);
                }
                else
                {
                    _tcs.TrySetResult(_result);
                }
            }
            return new ValueTask<T>(_tcs.Task);
        }

        public void SetReuslt(T result)
        {
            if (_completed)
            {
                return;
            }
            _completed = true;
            _result = result;
            _core.SetResult(result);        // core 需要值，传 true 占位
            _tcs?.TrySetResult(result);
        }

        public void SetException(Exception ex)
        {
            if (_completed)
            {
                return;
            }
            _completed = true;
            _error = ex;
            _core.SetException(ex);
            _tcs?.TrySetException(ex);
        }

        public T GetResult(short token)
        {
            try
            {
                return _core.GetResult(token);
            }
            finally
            {
                if (_pool != null)
                {
                    _returnAction?.Invoke(this);
                    Reset();
                    _pool.Return(this);
                    _pool = null;
                }
            }
        }

        public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);

        public void OnCompleted(Action<object> continuation, object state, short token, ValueTaskSourceOnCompletedFlags flags)
            => _core.OnCompleted(continuation, state, token, flags);
    }
}