/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using PBBox.Core.Timing;

namespace PBBox.Core.AssetManagement
{
    public abstract partial class AssetLoaderBase : IAssetLoader, IDisposable
    {
        public string Key { get; protected set; } = null;
        public int ReferenceCount { get; protected set; } = 0;
        public double LastReleaseTime { get; protected set; } = 0.0;
        //public event Action<IAssetLoader> OnLoadCompleted;

        protected object _asset = null;
        protected Task _loadingTask = null;
        
        public bool IsLoading => _loadingTask != null;
        public object CachedAsset => _asset;
        protected bool IsDisposed { get; private set; } = false;
        protected abstract string LogTag { get; }


        public AssetLoaderBase(string key)
        {
            Key = key;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual bool IsAssetVaild()
        {
            return _asset != null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected TAsset TryCastAsset<TAsset>() where TAsset : class
        {
            TAsset asset = _asset as TAsset;
            if (asset == null)
            {
                Log.Error($"Failed to cast cached asset '{Key}' to type '{typeof(TAsset)}'.", LogTag, Log.PBBoxLoggerName);
            }
            return asset;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TAsset AcquireAsset<TAsset>() where TAsset : class
        {
            return AcquireAssetImpl<TAsset, TAsset>();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IList<TAsset> AcquireAssetList<TAsset>() where TAsset : class
        {
            return AcquireAssetImpl<IList<TAsset>, TAsset>();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Task<TAsset> AcquireAssetAsync<TAsset>(Action<TAsset> onFinish = null) where TAsset : class
        {
            return AcquireAssetAsyncImpl<TAsset, TAsset>(onFinish, null);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Task<IList<TAsset>> AcquireAssetListAsync<TAsset>(Action<IList<TAsset>> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class
        {
            return AcquireAssetAsyncImpl<IList<TAsset>, TAsset>(onFinish, onLoadOne);
        }

        protected TResult AcquireAssetImpl<TResult, TAsset>() where TAsset : class where TResult : class
        {
            ReferenceCount++;
            TResult result = null;
            if (IsAssetVaild())
            {
                result = TryCastAsset<TResult>();
            }
            else
            {
                try
                {
                    if (typeof(TResult) == typeof(TAsset))
                    {
                        result = LoadImpl<TResult>();
                    }
                    else
                    {
                        // TResult是IList<TAsset>
                        result = LoadAllImpl<TAsset>() as TResult;
                    }
                }
                catch (System.Exception ex)
                {
                    Log.Error($"Exception occurred while loading asset '{Key}': {ex}", LogTag, Log.PBBoxLoggerName);
                }
                _asset = result;
#if PB_TEST_LOG
                if (_asset != null)
                {
                    Log.Debug($"Asset loaded: {Key}, Type: {typeof(TResult)}", LogTag, Log.PBBoxLoggerName);
                }
#endif
            }
            if (result == null)
            {
                ReferenceCount = Math.Max(ReferenceCount - 1, 0);
            }
            return result;
        }

        protected async Task<TResult> AcquireAssetAsyncImpl<TResult,TAsset>(Action<TResult> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class where TResult : class
        {
            ReferenceCount++;
            TResult result = null;
            if (IsAssetVaild())
            {
                result = TryCastAsset<TResult>();
            }
            else if (_loadingTask != null)
            {
                // 等待之前的加载完成
                if (_loadingTask is Task<TResult> assetTask)
                {
                    result = await assetTask;
                    if (IsDisposed)
                    {
                        return null;
                    }
                }
                else
                {
                    Log.Error($"Loading task is not of type Task<{nameof(TResult)}>.", LogTag, Log.PBBoxLoggerName);
                }
            }
            else
            {
#if PB_TEST_LOG
                Log.Debug($"Starting async load for asset: {Key}, Type: {typeof(TResult)}", LogTag, Log.PBBoxLoggerName);
#endif
                try
                {
                    if (typeof(TResult) == typeof(TAsset))
                    {
                        _loadingTask = LoadAsyncImpl<TResult>();
                    }
                    else
                    {
                        //TResult是IList<TAsset>
                        _loadingTask = LoadAllAsyncImpl<TAsset>(onLoadOne);
                    }
                    result = await (_loadingTask as Task<TResult>);
                }
                catch (System.Exception ex)
                {
                    Log.Error($"Exception occurred while loading asset '{Key}': {ex}", LogTag, Log.PBBoxLoggerName);
                }
                _loadingTask = null;
                if (IsDisposed)
                {
                    return null;
                }
                _asset = result;
#if PB_TEST_LOG
                if (_asset != null)
                {
                    Log.Debug($"Async asset loaded: {Key}, Type: {typeof(TResult)}", LogTag, Log.PBBoxLoggerName);
                }
#endif
            }
            if (result == null)
            {
                ReferenceCount = Math.Max(ReferenceCount - 1, 0);
            }
            onFinish?.Invoke(result);
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReleaseAsset()
        {
            ReferenceCount = Math.Max(ReferenceCount - 1, 0);
            LastReleaseTime = Clocks.StopwatchCached.Now;
        }

        public bool TryUnloadAsset()
        {
            if (ReferenceCount > 0)
            {
                Log.Error($"Cannot release asset '{Key}' because its reference count is greater than zero.", LogTag, Log.PBBoxLoggerName);
                return false;
            }
            if (IsLoading)
            {
                Log.Error($"Asset '{Key}' is still loading. Cannot release it now.", LogTag, Log.PBBoxLoggerName);
                return false;
            }
            if (UnloadImpl())
            {
                _asset = null;
#if PB_TEST_LOG || UNITY_EDITOR
                Log.Debug($"Asset unloaded: {Key}", LogTag, Log.PBBoxLoggerName);
#endif
                return true;
            }
            return false;
        }

        protected abstract TAsset LoadImpl<TAsset>() where TAsset : class;
        protected abstract IList<TAsset> LoadAllImpl<TAsset>() where TAsset : class;
        protected abstract Task<TAsset> LoadAsyncImpl<TAsset>() where TAsset : class;
        protected abstract Task<IList<TAsset>> LoadAllAsyncImpl<TAsset>(Action<TAsset> onLoadOne) where TAsset : class;
        protected abstract bool UnloadImpl();
        protected abstract void OnDispose();

        void IDisposable.Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            OnDispose();
            ReferenceCount = 0;
            _loadingTask = null;
            _asset = null;
            Key = null;
        }
    }
}