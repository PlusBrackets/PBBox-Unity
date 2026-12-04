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
        
    public abstract partial class AssetLoaderNew : IAssetLoader, IDisposable
    {

        internal IAssetOperate Operate { get; private set; }
        public AssetKey Key { get; protected set; } = default;
        public object CachedAsset => Operate?.AssetObj;
        public int ReferenceCount => Operate?.ReferenceCount ?? 0;
        public double LastReleaseTime => Operate?.LastReleaseTime ?? 0.0;
        public bool IsLoading => Operate?.IsLoading ?? false;
        public bool IsDisposed { get; private set; } = false;
        protected abstract string LogTag { get; }

        public event Action<IAssetLoader, IAssetOperate> OnReferenceCountToZero;

        public AssetLoaderNew(AssetKey key)
        {
            Key = key;
        }

        protected abstract AssetOperate<T> CreateOperate<T>() where T : class;
        protected abstract TAsset LoadAsset<TAsset>() where TAsset : class;
        protected abstract IList<TAsset> LoadAssetList<TAsset>() where TAsset : class;
        protected abstract void LoadAssetAsync<TAsset>(Action<TAsset> onFinish) where TAsset : class;
        protected abstract void LoadAssetListAsync<TAsset>(Action<IList<TAsset>> onFinish, Action<TAsset> onLoadOne) where TAsset : class;
        protected abstract bool UnloadAsset();
        protected abstract void OnDispose();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual bool IsAssetValid()
        {
            return CachedAsset != null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private AssetOperate<T> GetOrCreateAssetOperateForAcquire<T>() where T : class
        {
            AssetOperate<T> op = null;
            if (Operate == null)
            {
                Operate = op = CreateOperate<T>();
                Operate.OnReferenceCountToZero += OnOperateRefCountDecreased;
            }
            else if (op == null)
            {
                op = Operate as AssetOperate<T>;
                if (op == null)
                {
                    throw new InvalidCastException($"Failed to cast cached asset '{Key}' to type '{typeof(T)}'.");
                }
            }
            return op;
        }

        public IAssetOperate<TAsset> GetAssetOperate<TAsset>() where TAsset : class
        {
            return Operate as AssetOperate<TAsset>;
        }

        public IAssetOperate GetAssetOperate()
        {
            return Operate;
        }

        private void OnOperateRefCountDecreased(IAssetOperate operate)
        {
            if (operate.ReferenceCount <= 0)
            {
                OnReferenceCountToZero?.Invoke(this, operate);
            }
        }


        public IAssetOperate<TAsset> LoadOrGetAsset<TAsset>() where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<TAsset>();
            if (!op.IsDone || !IsAssetValid())
            {
                // 是否在异步加载中途进行加载
                bool isloadInAsyncLoading = op.IsLoading;
                if (!op.IsLoading)
                {
                    op.SetLoadStart();
                }
                int loadingVer = op.LoadingVersion;
                // 即使有异步正在加载，也调用同步处理，若不支持应由LoadAsset抛出异常
                TAsset asset = null;
                try
                {
                    asset = LoadAsset<TAsset>();
                }
                catch
                {
                    if (!isloadInAsyncLoading)
                    {
                        // 避免占用异步加载的设置
                        op.SetLoadCompleteSafe(asset, loadingVer);
                    }
                    throw;
                }
                op.SetLoadCompleteSafe(asset, loadingVer);
            }
            return op;
        }

        public IAssetOperate<IList<TAsset>> LoadOrGetAssetList<TAsset>() where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<IList<TAsset>>();
            if (!op.IsDone || !IsAssetValid())
            {
                bool isloadInAsyncLoading = op.IsLoading;
                if (!op.IsLoading)
                {
                    op.SetLoadStart();
                }
                int loadingVer = op.LoadingVersion;
                // 即使有异步正在加载，也调用同步处理，若不支持应由LoadAssetList抛出异常
                IList<TAsset> assetList = null;
                try
                {
                    assetList = LoadAssetList<TAsset>();
                }
                catch
                {
                    if (!isloadInAsyncLoading)
                    {
                        op.SetLoadCompleteSafe(null, loadingVer);
                    }
                    throw;
                }
                op.SetLoadCompleteSafe(assetList, loadingVer);
            }
            return op;
        }

        public IAssetOperate<TAsset> LoadOrGetAssetAsync<TAsset>() where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<TAsset>();
            if (op.IsDone && IsAssetValid())
            {
                return op;
            }
            if (!op.IsLoading)
            {
                int loadingVer = op.SetLoadStart();
                try
                {
                    LoadAssetAsync<TAsset>(asset => op.SetLoadCompleteSafe(asset, loadingVer));
                }
                catch
                {
                    op.SetLoadCompleteSafe(null, loadingVer);
                    throw;
                }
            }
            return op;
        }

        //TODO 处理LoadOne在命中缓存和已存在加载时的回调问题
        public IAssetOperate<IList<TAsset>> LoadOrGetAssetListAsync<TAsset>(Action<TAsset> onLoadOne = null) where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<IList<TAsset>>();
            if (op.IsDone && IsAssetValid())
            {
                return op;
            }
            if (!op.IsLoading)
            {
                int loadingVer = op.SetLoadStart();
                try
                {
                    LoadAssetListAsync<TAsset>(asset => op.SetLoadCompleteSafe(asset, loadingVer), onLoadOne);
                }
                catch
                {
                    op.SetLoadCompleteSafe(null, loadingVer);
                    throw;
                }
            }
            return op;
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
            if (UnloadAsset())
            {
                Operate?.Release();
#if PB_TEST_LOG || UNITY_EDITOR
                Log.Debug($"Asset unloaded: {Key}", LogTag, Log.PBBoxLoggerName);
#endif
                return true;
            }
            return false;
        }

        void IDisposable.Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            OnDispose();
            Operate?.Release();
            Operate = null;
            Key = default;
            OnReferenceCountToZero = null;
        }
    }
}