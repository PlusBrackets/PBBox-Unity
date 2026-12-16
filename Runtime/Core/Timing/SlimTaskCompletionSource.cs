/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PBBox.Core.Timing
{
    /// <summary>
    /// <para>表示一个可池化的轻量级任务完成源。提供首次使用无GC的ValueTask，后续重复获取时会创建Task作为ValueTask的源以保证重复await时正常。</para>
    /// <para>首次获取的ValueTask需要保证消费，否则不会出发已消费回调</para>
    /// <para>未处理多线程安全问题</para>
    /// </summary>
    #if UNITY_5_3_OR_NEWER
    [AutoStaticsCleanup]
    #endif
    public sealed partial class SlimTaskCompletionSource<T> : IValueTaskSource<T>, IValueTaskSource
    {
        private static SlimTaskCompletionSourcePool<T> s_SharedPool = new SlimTaskCompletionSourcePool<T>().SetAutoClearExpried(true);
        // 泛型 core 必须给一个类型参数；bool 是最轻量的占位
        private ManualResetValueTaskSourceCore<T> _core = new();
        private TaskCompletionSource<T> _tcs;          // 非泛型，延迟创建
        private bool _firstIssued = true;
        private bool _completed = false;
        private T _result;
        private Exception _error;
        public Exception Error => _error;
        private bool _isAutoReturnPool = false;

        private Action<SlimTaskCompletionSource<T>> _onResultComsumed;
        internal SlimTaskCompletionSource<T> Next;

        /// <summary>
        /// 指示该ValueTask是否是第一次被发出。
        /// </summary>
        public bool IsFirstIssued => _firstIssued;
        //public short Version => _core.Version;
        /// <summary>
        /// Source的版本号，Reset后会自增。
        /// </summary>
        public short Version { get; private set; } = 0;


        /// <summary>
        /// 判断任务是否已完成或版本是否过期。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsDone(short sourceVersion)
        {
            return sourceVersion != Version || _completed;
        }

        /// <summary>
        /// 判断任务是否已完成。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsDone()
        {
            return _completed;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static SlimTaskCompletionSource<T> Rent(bool autoReturn)
        {
            var instance = s_SharedPool.Rent();
            instance._isAutoReturnPool = autoReturn;
            return instance;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Return(SlimTaskCompletionSource<T> instance)
        {
            instance.Reset();
            instance._isAutoReturnPool = false;
            s_SharedPool.Return(instance);
        }

        /// <summary>
        /// 设置在结果被消费后的回调，触发一次或Reset后即清空。
        /// </summary>
        public SlimTaskCompletionSource<T> SetOnResultConsumed(Action<SlimTaskCompletionSource<T>> callback)
        {
            _onResultComsumed = callback;
            return this;
        }

        public void Reset()
        {
            unchecked
            {
                Version++;
            }
            _firstIssued = true;
            _onResultComsumed = null;
            _completed = false;
            _error = null;
            _tcs = null;
            _result = default;
            _core.Reset();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public SlimTaskHandle<T> GetSlimTask()
        {
            return new SlimTaskHandle<T>(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ValueTask<T> GetValueTask()
        {
            if (_firstIssued)
            {
                _firstIssued = false;
                return new ValueTask<T>(this, _core.Version);
            }
            return new ValueTask<T>(GetTask());
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ValueTask GetValueTaskNonGeneric()
        {
            if (_firstIssued)
            {
                _firstIssued = false;
                return new ValueTask(this, _core.Version);
            }
            return new ValueTask(GetTask());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Task<T> GetTask()
        {
            _tcs ??= new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (_completed)
            {
                if(_error is OperationCanceledException canceled)
                {
                    _tcs.TrySetCanceled(canceled.CancellationToken);
                }
                else if (_error != null)
                {
                    _tcs.TrySetException(_error);
                }
                else
                {
                    _tcs.TrySetResult(_result);
                }
            }
            return _tcs.Task;
        }

        public bool TrySetResult(T result)
        {
            if (_completed)
            {
                return false;
            }
            _completed = true;
            _result = result;
            _tcs?.TrySetResult(result);
            _core.SetResult(result);        // core 需要值，传 true 占位
            return true;
        }

        public bool TrySetException(Exception ex)
        {
            if (ex == null)
            {
                throw new ArgumentNullException(nameof(ex));
            }
            if (_completed)
            {
                return false;
            }

            _completed = true;
            _error = ex;

            if (ex is OperationCanceledException canceled)
            {
                _tcs?.TrySetCanceled(canceled.CancellationToken);
            }
            else
            {
                _tcs?.TrySetException(ex);
            }
            _core.SetException(ex);
            return true;
        }

        public bool TrySetCanceled()
        {
            if (_completed)
            {
                return false;
            }
            return TrySetException(new OperationCanceledException());
        }

        public bool TrySetCanceled(CancellationToken cancellationToken)
        {
            if (_completed)
            {
                return false;
            }
            return TrySetException(new OperationCanceledException(cancellationToken));
        }

        public T GetResult(short token)
        {
            if (_core.GetStatus(token) == ValueTaskSourceStatus.Pending)
            {
                throw new InvalidOperationException("The task has not completed.");
            }
            try
            {
                return _core.GetResult(token);
            }
            finally
            {
                var callback = _onResultComsumed;
                _onResultComsumed = null;
                callback?.Invoke(this);
                if (_isAutoReturnPool)
                {
                    Return(this);
                }
            }
        }

        void IValueTaskSource.GetResult(short token)
        {
            if (_core.GetStatus(token) == ValueTaskSourceStatus.Pending)
            {
                throw new InvalidOperationException("The task has not completed.");
            }
            try
            {
                _core.GetResult(token);
            }
            finally
            {
                var callback = _onResultComsumed;
                _onResultComsumed = null;
                callback?.Invoke(this);
                if (_isAutoReturnPool)
                {
                    Return(this);
                }
            }
        }

        public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);

        public void OnCompleted(Action<object> continuation, object state, short token, ValueTaskSourceOnCompletedFlags flags)
            => _core.OnCompleted(continuation, state, token, flags);

    }
}