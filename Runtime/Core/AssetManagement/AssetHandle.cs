/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

using System;
using System.Threading.Tasks;

namespace PBBox.Core.AssetManagement
{
    internal sealed class AssetHandleState : IDisposable
    {
        public bool IsDisposed { get; private set; } = false;

        public void Dispose()
        {
            IsDisposed = true;
        }
    }

    public partial struct AssetHandle<T> : IDisposable where T : class
    {
        private IAssetOperate<T> _op;
        private AssetHandleState _state;
        private readonly Exception _exception;

        internal IAssetOperate<T> Operate
        {
            get
            {
                if (_op == null || _op.IsDisposed)
                {
                    throw new InvalidOperationException("AssetOperate is null or disposed.");
                }
                return _op;
            }
        }

        public AssetKey Key => _op?.Key ?? default;
        public Task<T> Task => _op?.Task?? System.Threading.Tasks.Task.FromException<T>(Exception ?? new Exception("AssetOperate is null."));
        public bool IsDone => Exception != null || (_op?.IsDone ?? false);
        public bool IsLoading => _op?.Status == AssetOperateStatus.Loading;
        public AssetOperateStatus Status => _op?.Status ?? AssetOperateStatus.Failed;
        public T Asset => _op?.Asset;
        /// <summary>
        /// 是否有效，未被释放、资源已加载或正在加载中、且未过期
        /// </summary>
        public bool IsValid => _op != null && !_op.IsDisposed && (_state == null || !_state.IsDisposed);
        /// <summary>
        /// 是否有效且存在资源实例
        /// </summary>
        public bool IsAssetValid => IsValid && _op.IsAssetValid;
        public Exception Exception => _exception ?? _op?.Exception;

        public event Action<AssetHandle<T>> OnLoadCompleted
        {
            add => Operate.OnLoadCompleted += value;
            remove
            {
                if (IsValid)
                {
                    _op.OnLoadCompleted -= value;
                }
            }
        }
        public event Action<object> OnLoadCompletedObject
        {
            add => Operate.OnLoadCompletedObject += value;
            remove
            {
                if (IsValid)
                {
                    _op.OnLoadCompletedObject -= value;
                }
            }
        }


        public AssetHandle(IAssetOperate<T> op)
        {
            _op = op;
            _state = null;
            _exception = null;
        }

        /// <summary>
        /// 通过已有的AssetHandle创建一个新的AssetHandle副本，并增加引用计数
        /// </summary>
        public AssetHandle(AssetHandle<T> handle)
        {
            _op = handle._op;
            _state = null;
            _exception = handle._exception;
            _op?.IncrementReferenceCount();
        }

        public AssetHandle(Exception exception)
        {
            _op = null;
            _state = null;
            _exception = exception;
        }

        /// <summary>
        /// 为该AssetHandle创建一个共享引用状态，避免传参导致的多个可释放副本
        /// </summary>
        public AssetHandle<T> EnableSharedReleaseState()
        {
            if (_state == null && IsValid)
            {
                _state = new AssetHandleState();
            }
            return this;
        }

        public bool Release()
        {
            bool result = false;
            if (IsValid)
            {
                if (_state == null || !_state.IsDisposed)
                {
                    _state?.Dispose();
                    _op.DecrementReferenceCount();
                    result = true;
                }
                else
                {
                    Log.Warning("Attempted to release an already released AssetHandle.", "AssetHandle", Log.PBBoxLoggerName);
                }
            }
            _state = null;
            _op = null;
            return result;
        }

        public void Dispose()
        {
            if (IsValid)
            {
                if (_state == null || !_state.IsDisposed)
                {
                    _state?.Dispose();
                    _op.DecrementReferenceCount();
                }
            }
            _op = null;
        }
    }
}