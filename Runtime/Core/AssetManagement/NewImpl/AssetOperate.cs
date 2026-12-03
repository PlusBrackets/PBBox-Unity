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
        object AssetObj { get; }
        Task<object> TaskObj { get; }
        bool IsDone { get; }
        bool IsLoading { get; }
        int Version { get; }
        int ReferenceCount { get; }
        double LastReleaseTime { get; }
    }

    public interface IAssetOperate<TAsset> : IAssetOperate where TAsset : class
    {
        TAsset Asset { get; }
        Task<TAsset> Task { get; }
    }

    public interface IAssetRefCountOperate
    {
        void DecreaseReference();
        void IncreaseReference();
    }

    public partial class AssetOperate<TAsset> : IAssetOperate<TAsset>, IAssetOperate, IAssetRefCountOperate where TAsset : class
    {
        private TaskCompletionSource<TAsset> _taskSource;
        private TaskCompletionSource<object> _taskSourceObject;

        public TAsset Asset { get; private set; }
        object IAssetOperate.AssetObj => Asset;
        public bool IsDone { get; private set; } = false;
        public bool IsLoading { get; private set; } = false;
        public int Version { get; private set; } = 0;

        public int ReferenceCount { get; private set; } = 0;
        public double LastReleaseTime { get; private set; } = 0.0;
        public bool IsDisposed { get; private set; } = false;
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

        public virtual void ResetAndStartLoad()
        {
            if (IsDisposed)
            {
                throw new ObjectDisposedException(nameof(AssetOperate<TAsset>));
            }
            Version++;
            IsLoading = true;
            IsDone = false;
            Asset = null;
            _taskSource = null;
            _taskSourceObject = null;
            ReferenceCount = 0;
        }

        public virtual void SetLoadComplete(TAsset asset)
        {
            if (IsDisposed)
            {
                throw new ObjectDisposedException(nameof(AssetOperate<TAsset>));
            }
            Asset = asset;
            IsLoading = false;
            IsDone = true;
            _taskSource?.TrySetResult(asset);
            _taskSourceObject?.TrySetResult(asset);
        }

        public void IncreaseReference()
        {
            ReferenceCount++;
        }

        public void DecreaseReference()
        {
            ReferenceCount--;
            if (ReferenceCount <= 0)
            {
                LastReleaseTime = Clocks.StopwatchCached.Now;
            }
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            Version++;
            IsLoading = false;
            IsDone = false;
            Asset = null;
            _taskSource?.TrySetCanceled();
            _taskSourceObject?.TrySetCanceled();
            ReferenceCount = 0;
        }
    }
}