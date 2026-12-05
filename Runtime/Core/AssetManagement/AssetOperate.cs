/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

using System;
using System.Threading.Tasks;
using PBBox.Core.Timing;

namespace PBBox.Core.AssetManagement
{
    public interface IAssetOperate : IDisposable
    {
        AssetKey Key { get; }
        object AssetObj { get; }
        Task<object> TaskObj { get; }

        bool IsDone { get; }
        int ReferenceCount { get; }
        double LastReleaseTime { get; }

        bool IsDisposed { get; }
        bool IsAssetValid { get; }
        Exception Exception { get; }
        AssetOperateStatus Status { get; }

        /// <summary>
        /// 引用计数减少到0时触发
        /// </summary>
        event Action<IAssetOperate> OnReferenceCountToZero;
        /// <summary>
        /// 资源加载完成时触发，触发后会自动取消订阅
        /// </summary>
        event Action<object> OnLoadCompletedObject;

        void IncrementReferenceCount();
        void DecrementReferenceCount();
    }

    public interface IAssetOperate<TAsset> : IAssetOperate where TAsset : class
    {
        TAsset Asset { get; }
        Task<TAsset> Task { get; }
        /// <summary>
        /// 资源加载完成时触发，触发后会自动取消订阅
        /// </summary>
        event Action<AssetHandle<TAsset>> OnLoadCompleted;
    }

    public enum AssetOperateStatus
    {
        None,
        Loading,
        Success,
        Failed
    }

    public sealed class AssetOperateErr
    {
        public static readonly Exception UnknownError = new Exception("Unknown error");
        public static readonly Exception OperateDisposedWhileLoading = new Exception("Operate disposed while loading");
        public Exception Exception { get; set; }
    }


    public partial class AssetOperate<TAsset> : IAssetOperate<TAsset>, IAssetOperate where TAsset : class
    {
        private TaskCompletionSource<TAsset> _taskSource;
        private TaskCompletionSource<object> _taskSourceObject;
        private readonly AssetKey _key;

        public AssetKey Key => _key;
        public TAsset Asset { get; private set; }
        object IAssetOperate.AssetObj => Asset;
        public bool IsDone => Status == AssetOperateStatus.Success || Status == AssetOperateStatus.Failed;
        public bool IsDisposed { get; private set; } = false;
        public Exception Exception { get; private set; } = null;
        public int ReferenceCount { get; private set; } = 0;
        public double LastReleaseTime { get; private set; } = 0.0;
        public AssetOperateStatus Status { get; private set; } = AssetOperateStatus.None;
        public Task<TAsset> Task
        {
            get
            {
                if (_taskSource == null)
                {
                    _taskSource = new TaskCompletionSource<TAsset>(TaskCreationOptions.RunContinuationsAsynchronously);
                    if (Status == AssetOperateStatus.Success)
                    {
                        _taskSource.SetResult(Asset);
                    }
                    else if (Status == AssetOperateStatus.Failed)
                    {
                        _taskSource.SetException(Exception ?? new Exception("Unknown error"));
                    }
                }
                return _taskSource.Task;
            }
        }
        Task<object> IAssetOperate.TaskObj
        {
            get
            {
                if (_taskSourceObject == null)
                {
                    _taskSourceObject = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
                    if (Status == AssetOperateStatus.Success)
                    {
                        _taskSourceObject.SetResult(Asset);
                    }
                    else if (Status == AssetOperateStatus.Failed)
                    {
                        _taskSourceObject.SetException(Exception ?? new Exception("Unknown error"));
                    }
                }
                return _taskSourceObject.Task;
            }
        }

        public bool IsAssetValid
        {
            get
            {
                if (!IsDone)
                {
                    return false;
                }
#if UNITY_5_3_OR_NEWER
                return Asset.SafeNullUnityObject() != null;
#else
                return Asset != null;
#endif
            }
        }

        public event Action<IAssetOperate> OnReferenceCountToZero;

        /// <summary>
        /// 加载完成一次性事件，触发后自动清空
        /// </summary>
        public event Action<AssetHandle<TAsset>> OnLoadCompleted;
        public event Action<object> OnLoadCompletedObject;


        public AssetOperate(AssetKey key)
        {
            _key = key;
        }

        public virtual bool TrySetLoadStart()
        {
            if (Status == AssetOperateStatus.Loading)
            {
                return false;
            }
            Status = AssetOperateStatus.Loading;
            Asset = null;
            if (_taskSource != null && _taskSource.Task.IsCompleted)
            {
                _taskSource = null;
            }
            if (_taskSourceObject != null && _taskSourceObject.Task.IsCompleted)
            {
                _taskSourceObject = null;
            }
            return true;
        }


        public bool TrySetLoadComplete(TAsset asset, Exception exception)
        {
            if (Status != AssetOperateStatus.Loading)
            {
                return false;
            }
            Status = exception != null ? AssetOperateStatus.Failed : AssetOperateStatus.Success;
            Asset = asset;
            Exception = exception;
            if (exception != null)
            {
                _taskSource?.TrySetException(exception);
                _taskSourceObject?.TrySetException(exception);
            }
            else
            {
                _taskSource?.TrySetResult(asset);
                _taskSourceObject?.TrySetResult(asset);
            }
            InvokeLoadCompleteOnce(asset);
            if (Status == AssetOperateStatus.Failed)
            {
                Dispose();
            }
            return true;
        }

        private void InvokeLoadCompleteOnce(TAsset asset)
        {
            var onLoadCompleteOnce = OnLoadCompleted;
            var onLoadCompleteOnceObject = OnLoadCompletedObject;
            OnLoadCompleted = null;
            OnLoadCompletedObject = null;
            try
            {
                onLoadCompleteOnce?.Invoke(new AssetHandle<TAsset>(this));
                onLoadCompleteOnceObject?.Invoke(asset);
            }
            catch (Exception ex)
            {
                Log.Error($"Error invoking load complete once: {ex}", nameof(AssetOperate<TAsset>), Log.PBBoxLoggerName);
            }
        }

        public void IncrementReferenceCount()
        {
            ReferenceCount++;
        }

        public void DecrementReferenceCount()
        {
            ReferenceCount--;
            if (ReferenceCount <= 0)
            {
                if (ReferenceCount < 0)
                {
                    Log.Error($"Reference count for asset '{Key}' went below zero.", nameof(AssetOperate<TAsset>), Log.PBBoxLoggerName);
                    return;
                }
                LastReleaseTime = Clocks.StopwatchCached.Now;
                OnReferenceCountToZero?.Invoke(this);
            }
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            if (Status == AssetOperateStatus.Loading)
            {
                TrySetLoadComplete(null, new Exception("Operate disposed while loading"));
            }
            else
            {
                _taskSource = null;
                _taskSourceObject = null;
            }
            Asset = null;
            OnLoadCompleted = null;
            OnLoadCompletedObject = null;
            OnReferenceCountToZero = null;
            Status = AssetOperateStatus.Failed;
            ReferenceCount = 0;
        }
    }
}