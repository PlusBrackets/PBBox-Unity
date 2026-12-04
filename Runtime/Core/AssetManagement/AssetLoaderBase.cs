///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//using System;
//using System.Collections.Generic;
//using System.Runtime.CompilerServices;
//using System.Threading.Tasks;
//using PBBox.Core.Timing;
//
//namespace PBBox.Core.AssetManagement
//{
//    public abstract partial class AssetLoaderBase : IAssetLoader, IDisposable
//    {
//        public string Key { get; protected set; } = null;
//        public int ReferenceCount { get; protected set; } = 0;
//        public double LastReleaseTime { get; protected set; } = 0.0;
//        //public event Action<IAssetLoader> OnLoadCompleted;
//
//        protected object _asset = null;
//        protected Task _loadingTask = null;
//        
//        public bool IsLoading => _loadingTask != null;
//        public object CachedAsset => _asset;
//        protected bool IsDisposed { get; private set; } = false;
//        protected abstract string LogTag { get; }
//        private IAssetOperate operate = null;
//
//
//        public AssetLoaderBase(string key)
//        {
//            Key = key;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public virtual bool IsAssetVaild()
//        {
//            return _asset != null;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        protected TAsset TryCastAsset<TAsset>() where TAsset : class
//        {
//            TAsset asset = _asset as TAsset;
//            if (asset == null)
//            {
//                Log.Error($"Failed to cast cached asset '{Key}' to type '{typeof(TAsset)}'.", LogTag, Log.PBBoxLoggerName);
//            }
//            return asset;
//        }
//        
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public IAssetOperate<TAsset> AcquireAsset<TAsset>() where TAsset : class
//        {
//            var op = operate as AssetOperate<TAsset>;
//            if (op == null && operate != null)
//            {
//                throw new InvalidOperationException($"Failed to cast operate to AssetOperate<{typeof(TAsset)}>.");
//            }
//            else if (op == null)
//            {
//                op = new AssetOperate<TAsset>();
//                operate = op;
//            }
//            if (!op.IsDone)
//            {
//                if (!op.IsLoading)
//                {
//                    op.ResetAndStartLoad();
//                }
//                op.SetLoadComplete(AcquireAssetInternal<TAsset, TAsset>());
//            }
//            return op;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public IAssetOperate<IList<TAsset>> AcquireAssetList<TAsset>() where TAsset : class
//        {
//            var op = operate as AssetOperate<IList<TAsset>>;
//            if (op == null && operate != null)
//            {
//                throw new InvalidOperationException($"Failed to cast operate to AssetOperate<{typeof(TAsset)}>.");
//            }
//            else if (op == null)
//            {
//                op = new AssetOperate<IList<TAsset>>();
//                operate = op;
//            }
//            if (!op.IsDone)
//            {
//                if (!op.IsLoading)
//                {
//                    op.ResetAndStartLoad();
//                }
//                op.SetLoadComplete(AcquireAssetInternal<IList<TAsset>, TAsset>());
//            }
//            return op;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public IAssetOperate<TAsset> AcquireAssetAsync<TAsset>(Action<TAsset> onFinish = null) where TAsset : class
//        {
//            //return AcquireAssetAsyncInternal<TAsset, TAsset>(onFinish, null);
//            var op = operate as AssetOperate<TAsset>;
//            if (op == null && operate != null)
//            {
//                throw new InvalidOperationException($"Failed to cast operate to AssetOperate<{typeof(TAsset)}>.");
//            }
//            else if (op == null)
//            {
//                op = new AssetOperate<TAsset>();
//                operate = op;
//            }
//            if (!op.IsDone)
//            {
//                if (!op.IsLoading)
//                {
//                    op.ResetAndStartLoad();
//                }
//                AcquireAssetAsyncInternal<TAsset, TAsset>(
//                    (asset) =>
//                {
//                    if (op.IsLoading)
//                    {
//                        op.SetLoadComplete(asset);
//                    }
//                    onFinish?.Invoke(asset);
//                }, null);
//            }
//            return op;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public IAssetOperate<IList<TAsset>> AcquireAssetListAsync<TAsset>(Action<IList<TAsset>> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class
//        {
//            //return AcquireAssetAsyncInternal<IList<TAsset>, TAsset>(onFinish, onLoadOne);
//            var op = operate as AssetOperate<IList<TAsset>>;
//            if (op == null && operate != null)
//            {
//                throw new InvalidOperationException($"Failed to cast operate to AssetOperate<{typeof(IList<TAsset>)}>.");
//            }
//            else if (op == null)
//            {
//                op = new AssetOperate<IList<TAsset>>();
//                operate = op;
//            }
//            if (!op.IsDone)
//            {
//                if (!op.IsLoading)
//                {
//                    op.ResetAndStartLoad();
//                }
//                AcquireAssetAsyncInternal<IList<TAsset>, TAsset>(
//                    (asset) =>
//                {
//                    if (op.IsLoading)
//                    {
//                        op.SetLoadComplete(asset);
//                    }
//                    onFinish?.Invoke(asset);
//                }, onLoadOne);
//            }
//            return op;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        private void TrySetResultToAsset<T>(ref T result) where T : class
//        {
//            if (result != null)
//            {
//                if (IsAssetVaild())
//                {
//                    result = TryCastAsset<T>();
//                }
//                else
//                {
//                    _asset = result;
//                }
//            }
//        }
//
//        protected TResult AcquireAssetInternal<TResult, TAsset>() where TAsset : class where TResult : class
//        {
//            ReferenceCount++;
//            TResult result = null;
//            if (IsAssetVaild())
//            {
//                result = TryCastAsset<TResult>();
//            }
//            else
//            {
//                try
//                {
//                    if (typeof(TResult) == typeof(TAsset))
//                    {
//                        result = LoadAsset<TResult>();
//                    }
//                    else
//                    {
//                        // TResult是IList<TAsset>
//                        result = LoadAssetList<TAsset>() as TResult;
//                    }
//                }
//                catch
//                {
//                    ReferenceCount = Math.Max(ReferenceCount - 1, 0);
//                    throw;
//                }
//                TrySetResultToAsset(ref result);
//#if PB_TEST_LOG
//                if (_asset != null)
//                {
//                    Log.Debug($"Asset loaded: {Key}, Type: {typeof(TResult)}", LogTag, Log.PBBoxLoggerName);
//                }
//#endif
//            }
//            if (result == null)
//            {
//                ReferenceCount = Math.Max(ReferenceCount - 1, 0);
//            }
//            return result;
//        }
//
//        protected async Task<TResult> AcquireAssetAsyncInternal<TResult,TAsset>(Action<TResult> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class where TResult : class
//        {
//            ReferenceCount++;
//            TResult result = null;
//            if (IsAssetVaild())
//            {
//                result = TryCastAsset<TResult>();
//            }
//            else if (_loadingTask != null)
//            {
//                // 等待之前的加载完成
//                if (_loadingTask is Task<TResult> assetTask)
//                {
//                    try
//                    {
//                        result = await assetTask;
//                    }
//                    catch
//                    {
//                        ReferenceCount = Math.Max(ReferenceCount - 1, 0);
//                        throw;
//                    }
//                    if (IsDisposed)
//                    {
//                        return null;
//                    }
//                    TrySetResultToAsset(ref result);
//                }
//                else
//                {
//                    Log.Error($"Loading task is not of type Task<{nameof(TResult)}>.", LogTag, Log.PBBoxLoggerName);
//                }
//            }
//            else
//            {
//#if PB_TEST_LOG
//                Log.Debug($"Starting async load for asset: {Key}, Type: {typeof(TResult)}", LogTag, Log.PBBoxLoggerName);
//#endif
//                try
//                {
//                    if (typeof(TResult) == typeof(TAsset))
//                    {
//                        _loadingTask = LoadAssetAsync<TResult>();
//                    }
//                    else
//                    {
//                        //TResult是IList<TAsset>
//                        _loadingTask = LoadAssetListAysnc<TAsset>(onLoadOne);
//                    }
//                    result = await (_loadingTask as Task<TResult>);
//                }
//                catch
//                {
//                    _loadingTask = null;
//                    ReferenceCount = Math.Max(ReferenceCount - 1, 0);
//                    throw;
//                }
//                _loadingTask = null;
//                if (IsDisposed)
//                {
//                    return null;
//                }
//                TrySetResultToAsset(ref result);
//#if PB_TEST_LOG
//                if (_asset != null)
//                {
//                    Log.Debug($"Async asset loaded: {Key}, Type: {typeof(TResult)}", LogTag, Log.PBBoxLoggerName);
//                }
//#endif
//            }
//            if (result == null)
//            {
//                ReferenceCount = Math.Max(ReferenceCount - 1, 0);
//            }
//            onFinish?.Invoke(result);
//            return result;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public void ReleaseAsset()
//        {
//            ReferenceCount = Math.Max(ReferenceCount - 1, 0);
//            LastReleaseTime = Clocks.StopwatchCached.Now;
//        }
//
//        public void ReleaseAsset<TAsset>(TAsset asset) where TAsset : class
//        {
//            ReleaseAsset();
//        }
//
//        public bool TryUnloadAsset()
//        {
//            if (ReferenceCount > 0)
//            {
//                Log.Error($"Cannot release asset '{Key}' because its reference count is greater than zero.", LogTag, Log.PBBoxLoggerName);
//                return false;
//            }
//            if (IsLoading)
//            {
//                Log.Error($"Asset '{Key}' is still loading. Cannot release it now.", LogTag, Log.PBBoxLoggerName);
//                return false;
//            }
//            if (UnloadAsset())
//            {
//                _asset = null;
//#if PB_TEST_LOG || UNITY_EDITOR
//                Log.Debug($"Asset unloaded: {Key}", LogTag, Log.PBBoxLoggerName);
//#endif
//                return true;
//            }
//            return false;
//        }
//
//
//        protected abstract TAsset LoadAsset<TAsset>() where TAsset : class;
//        protected abstract IList<TAsset> LoadAssetList<TAsset>() where TAsset : class;
//        protected abstract Task<TAsset> LoadAssetAsync<TAsset>() where TAsset : class;
//        protected abstract Task<IList<TAsset>> LoadAssetListAysnc<TAsset>(Action<TAsset> onLoadOne) where TAsset : class;
//        protected abstract bool UnloadAsset();
//        protected abstract void OnDispose();
//
//        void IDisposable.Dispose()
//        {
//            if (IsDisposed)
//            {
//                return;
//            }
//            IsDisposed = true;
//            OnDispose();
//            ReferenceCount = 0;
//            _loadingTask = null;
//            _asset = null;
//            Key = null;
//        }
//
//    }
//}