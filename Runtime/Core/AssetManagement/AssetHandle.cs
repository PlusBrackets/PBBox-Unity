/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

using System;
using System.Collections;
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

    /// <summary>
    /// 表示对资源的引用句柄，管理资源的加载状态和引用计数。是struct类型，传值时需注意可多次release
    /// </summary>
    public partial struct AssetHandle: IDisposable, IEnumerator
    {
        private IAssetOperate _op;
        private AssetHandleState _state;
        private readonly Exception _exception;

        public AssetKey Key => _op?.Key ?? default;
        public Task<object> Task => _op?.TaskObj ?? System.Threading.Tasks.Task.FromResult<object>(null);
        public bool IsDone => !IsValid || (_op?.IsDone ?? true);
        public bool IsLoading => _op?.Status == AssetOperateStatus.Loading;
        public AssetOperateStatus Status => _op?.Status ?? AssetOperateStatus.Failed;
        public object Asset => _op?.AssetObj;
        /// <summary>
        /// 是否有效，未被释放、资源已加载或正在加载中、且未过期
        /// </summary>
        public bool IsValid => _op != null && !_op.IsDisposed && (_state == null || !_state.IsDisposed);
        /// <summary>
        /// 是否有效且存在资源实例
        /// </summary>
        public bool IsAssetValid => IsValid && _op.IsAssetValid;
        public Exception Exception => _exception ?? _op?.Exception;

        object IEnumerator.Current => Asset;

        /// <summary>
        /// 当资源加载完成时触发的事件，参数为object类型的资源实例
        /// </summary>
        public event Action<object> OnLoadCompletedObject
        {
            add
            {
                if (_op != null && !_op.IsDisposed)
                {
                    _op.OnLoadCompletedObject += value;
                }
                else
                {
                    Log.Error("Attempted to add OnLoadCompletedObject handler, but the asset operation is null or disposed.", "AssetHandle", Log.PBBoxLoggerName);
                }
            }
            remove
            {
                if (_op != null)
                {
                    _op.OnLoadCompletedObject -= value;
                }
            }
        }

        public AssetHandle(IAssetOperate op)
        {
            _op = op;
            _state = null;
            _exception = null;
        }

        public AssetHandle(Exception exception)
        {
            _op = null;
            _state = null;
            _exception = exception;
        }

        internal AssetHandle(IAssetOperate op, AssetHandleState state, Exception exception)
        {
            _op = op;
            _state = state;
            _exception = exception;
        }

        public AssetHandle<T> Convert<T>() where T : class
        {
            return new AssetHandle<T>((IAssetOperate<T>)_op, _state, _exception);
        }

        /// <summary>
        /// 为该AssetHandle创建一个共享引用状态，避免传参导致的多个可释放副本
        /// </summary>
        public AssetHandle EnableSharedReleaseState()
        {
            if (_state == null && IsValid)
            {
                _state = new AssetHandleState();
            }
            return this;
        }

        /// <summary>
        /// 获取一个新的AssetHandle，若当前AssetHandle有效则增加引用计数
        /// </summary>
        /// <returns></returns>
        public AssetHandle Retain()
        {
            if (_op != null && !_op.IsDisposed)
            {
                _op?.IncrementReferenceCount();
            }
            return new AssetHandle(_op, null, _exception);
        }

        public bool Release()
        {
            bool result = false;
            if (IsValid)
            {
                _state?.Dispose();
                _op.DecrementReferenceCount();
                result = true;
            }
            _state = null;
            _op = null;
            return result;
        }

        public void Dispose()
        {
            if (IsValid)
            {
                _state?.Dispose();
                _op.DecrementReferenceCount();
            }
            _op = null;
        }

        bool IEnumerator.MoveNext()
        {
            return IsDone;
        }

        void IEnumerator.Reset() { }
    }
    
    
    /// <summary>
    /// 表示对资源的引用句柄，管理资源的加载状态和引用计数。是struct类型，传值时需注意可多次release
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public partial struct AssetHandle<T> : IDisposable, IEnumerator where T : class
    {
        private IAssetOperate<T> _op;
        private AssetHandleState _state;
        private readonly Exception _exception;

        public AssetKey Key => _op?.Key ?? default;
        public Task<T> Task => _op?.Task?? System.Threading.Tasks.Task.FromResult<T>(null);
        public bool IsDone => !IsValid || (_op?.IsDone ?? true);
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

        object IEnumerator.Current => Asset;
        /// <summary>
        /// 当资源加载完成时触发的事件
        /// </summary>
        public event Action<AssetHandle<T>> OnLoadCompleted
        {
            add
            {
                if (_op != null && !_op.IsDisposed)
                {
                    _op.OnLoadCompleted += value;
                }
                else
                {
                    Log.Error("Attempted to add OnLoadCompleted handler, but the asset operation is null or disposed.", "AssetHandle", Log.PBBoxLoggerName);
                }
            }
            remove
            {
                if (_op != null)
                {
                    _op.OnLoadCompleted -= value;
                }
            }
        }
        /// <summary>
        /// 当资源加载完成时触发的事件，参数为object类型的资源实例
        /// </summary>
        public event Action<object> OnLoadCompletedObject
        {
            add
            {
                if (_op != null && !_op.IsDisposed)
                {
                    _op.OnLoadCompletedObject += value;
                }
                else
                {
                    Log.Error("Attempted to add OnLoadCompletedObject handler, but the asset operation is null or disposed.", "AssetHandle", Log.PBBoxLoggerName);
                }
            }
            remove
            {
                if (_op != null)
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

        public AssetHandle(Exception exception)
        {
            _op = null;
            _state = null;
            _exception = exception;
        }

        internal AssetHandle(IAssetOperate<T> op, AssetHandleState state, Exception exception)
        {
            _op = op;
            _state = state;
            _exception = exception;
        }

        public static implicit operator AssetHandle(AssetHandle<T> handle)
        {
            return new AssetHandle(handle._op, handle._state, handle._exception);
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

        /// <summary>
        /// 获取一个新的AssetHandle并增加引用计数
        /// </summary>
        /// <returns></returns>
        public AssetHandle<T> Retain()
        {
            if (IsValid)
            {
                _op.IncrementReferenceCount();
            }
            return new AssetHandle<T>(_op, _state, _exception);
        }

        public bool Release()
        {
            bool result = false;
            if (IsValid)
            {
                _state?.Dispose();
                _op.DecrementReferenceCount();
                result = true;
            }
            _state = null;
            _op = null;
            return result;
        }

        public void Dispose()
        {
            if (IsValid)
            {
                _state?.Dispose();
                _op.DecrementReferenceCount();
            }
            _op = null;
        }

        bool IEnumerator.MoveNext()
        {
            return !IsDone;
        }

        void IEnumerator.Reset() { }
    }
}