/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

using System;
using System.Threading.Tasks;
using PBBox.Core.Timing;

namespace PBBox.Core.AssetManagement
{
    public interface IAssetOperate
    {
        AssetKey Key{ get; }
        object AssetObj { get; }
        Task<object> TaskObj { get; }
        bool IsDone { get; }
        bool IsLoading { get; }
        int Version { get; }
        int ReferenceCount { get; }
        double LastReleaseTime { get; }
        bool IsAssetValid { get; }
        /// <summary>
        /// 引用计数减少到0时触发
        /// </summary>
        event Action<IAssetOperate> OnReferenceCountToZero;
        event Action<object> OnLoadCompleteOnceObject;
        void IncrementReferenceCount();
        void DecrementReferenceCount();
        void Release();
    }

    public interface IAssetOperate<TAsset> : IAssetOperate where TAsset : class
    {
        TAsset Asset { get; }
        Task<TAsset> Task { get; }
        event Action<TAsset> OnLoadCompleteOnce;
    }


    public partial class AssetOperate<TAsset> : IAssetOperate<TAsset>, IAssetOperate where TAsset : class
    {
        private TaskCompletionSource<TAsset> _taskSource;
        private TaskCompletionSource<object> _taskSourceObject;
        private readonly AssetKey _key;

        public AssetKey Key => _key;
        public TAsset Asset { get; private set; }
        object IAssetOperate.AssetObj => Asset;
        public bool IsDone { get; private set; } = false;
        public bool IsLoading { get; private set; } = false;
        public int Version { get; private set; } = 0;
        public int LoadingVersion { get; private set; } = 0;

        public int ReferenceCount { get; private set; } = 0;
        public double LastReleaseTime { get; private set; } = 0.0;
        public Task<TAsset> Task
        {
            get
            {
                if (_taskSource == null)
                {
                    _taskSource = new TaskCompletionSource<TAsset>(TaskCreationOptions.RunContinuationsAsynchronously);
                    if (IsDone)
                    {
                        _taskSource.SetResult(Asset);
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
                    if (IsDone)
                    {
                        _taskSourceObject.SetResult(Asset);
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
        public event Action<TAsset> OnLoadCompleteOnce;
        public event Action<object> OnLoadCompleteOnceObject;


        public AssetOperate(AssetKey key)
        {
            _key = key;
        }

        public virtual int SetLoadStart()
        {
            LoadingVersion++;
            IsLoading = true;
            IsDone = false;
            Asset = null;
            if (_taskSource != null && _taskSource.Task.IsCompleted)
            {
                _taskSource = null;
            }
            if (_taskSourceObject != null && _taskSourceObject.Task.IsCompleted)
            {
                _taskSourceObject = null;
            }
            return LoadingVersion;
        }

        public virtual void SetLoadComplete(TAsset asset)
        {
            Asset = asset;
            IsLoading = false;
            IsDone = true;
            _taskSource?.TrySetResult(asset);
            _taskSourceObject?.TrySetResult(asset);
            TryInvokeLoadCompleteOnce(asset);
        }

        public void SetLoadCompleteSafe(TAsset asset, int loadingVersion)
        {
            if (!IsDone && IsLoading && loadingVersion == LoadingVersion)
            {
                SetLoadComplete(asset);
            }
        }

        private void TryInvokeLoadCompleteOnce(TAsset asset)
        {
            var onLoadCompleteOnce = OnLoadCompleteOnce;
            var onLoadCompleteOnceObject = OnLoadCompleteOnceObject;
            OnLoadCompleteOnce = null;
            OnLoadCompleteOnceObject = null;
            try
            {
                onLoadCompleteOnce?.Invoke(asset);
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
            CheckRefCountZero();
        }

        private void CheckRefCountZero()
        {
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

        public void Release()
        {
            SetLoadCompleteSafe(null, LoadingVersion);
            LoadingVersion++;
            Version++;
            IsLoading = false;
            IsDone = false;
            Asset = null;
            _taskSource = null;
            _taskSourceObject = null;
            ReferenceCount = 0;
        }
    }
}