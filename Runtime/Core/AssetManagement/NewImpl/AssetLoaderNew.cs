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
        public AssetKey Key { get; protected set; } = default;

        public object CachedAsset => Operate?.AssetObj;
        public bool IsDisposed { get; private set; } = false;
        protected abstract string LogTag { get; }

        internal IAssetOperate Operate { get; private set; }


        public int ReferenceCount => Operate?.ReferenceCount ?? 0;
        public double LastReleaseTime => Operate?.LastReleaseTime ?? 0.0;
        public bool IsLoading => Operate?.IsLoading ?? false;

        public event Action<IAssetLoader, IAssetOperate> OnReferenceCountZero;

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
                Operate.OnReferenceCountDecreased += OnOperateRefCountDecreased;
            }
            else if (op == null)
            {
                op = Operate as AssetOperate<T>;
                if (op == null)
                {
                    throw new InvalidCastException(Log.DecoException(
                        $"Failed to cast cached asset '{Key}' to type '{typeof(T)}'.", LogTag, Log.PBBoxLoggerName));
                }
            }
            return op;
        }

        private void OnOperateRefCountDecreased(IAssetOperate operate)
        {
            if (operate.ReferenceCount <= 0)
            {
                OnReferenceCountZero?.Invoke(this, operate);
            }
        }

        public IAssetOperate<TAsset> AcquireAsset<TAsset>() where TAsset : class
        {
            //return AcquireAssetInternal<TAsset, TAsset>();
            var op = GetOrCreateAssetOperateForAcquire<TAsset>();
            if (!op.IsDone || !IsAssetValid())
            {
                bool isloadInAsyncLoading = op.IsLoading;
                if (!op.IsLoading)
                {
                    op.SetLoadStart();
                }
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
                        op.SetLoadCompleteSafe(asset);
                    }
                    throw;
                }
                op.SetLoadComplete(asset);
            }
            op.IncrementReferenceCount();
            return op;
        }

        public IAssetOperate<IList<TAsset>> AcquireAssetList<TAsset>() where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<IList<TAsset>>();
            if (!op.IsDone || !IsAssetValid())
            {
                bool isloadInAsyncLoading = op.IsLoading;
                if (!op.IsLoading)
                {
                    op.SetLoadStart();
                }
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
                        op.SetLoadCompleteSafe(null);
                    }
                    throw;
                }
                op.SetLoadComplete(assetList);
            }
            op.IncrementReferenceCount();
            return op;
        }

        public IAssetOperate<TAsset> AcquireAssetAsync<TAsset>(Action<TAsset> onFinish = null) where TAsset : class
        {
            //return AcquireAssetAsyncInternal<TAsset, TAsset>(onFinish, null);
            var op = GetOrCreateAssetOperateForAcquire<TAsset>();
            op.IncrementReferenceCount();
            if (op.IsDone && IsAssetValid())
            {
                onFinish?.Invoke(op.Asset);
                return op;
            }
            if (onFinish != null)
            {
                op.OnLoadCompleteOnce += onFinish;
            }
            if (!op.IsLoading)
            {
                op.SetLoadStart();
                try
                {
                    LoadAssetAsync<TAsset>(asset =>
                    {
                        op.SetLoadCompleteSafe(asset);
                    });
                }
                catch
                {
                    if (op.IsLoading)
                    {
                        op.SetLoadCompleteSafe(null);
                        op.DecrementReferenceCount();
                    }
                    throw;
                }
            }
            return op;
        }

        public IAssetOperate<IList<TAsset>> AcquireAssetListAsync<TAsset>(Action<IList<TAsset>> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<IList<TAsset>>();
            op.IncrementReferenceCount();
            if (op.IsDone && IsAssetValid())
            {
                onFinish?.Invoke(op.Asset);
                return op;
            }
            if (onFinish != null)
            {
                op.OnLoadCompleteOnce += onFinish;
            }
            if (op.IsLoading)
            {
                return op;
            }
            op.SetLoadStart();
            try
            {
                LoadAssetListAsync<TAsset>(asset =>
                {
                    op.SetLoadCompleteSafe(asset);
                }, onLoadOne);
            }
            catch
            {
                if (op.IsLoading)
                {
                    op.DecrementReferenceCount();
                    op.SetLoadCompleteSafe(null);
                }
                throw;
            }
            return op;
        }

        public bool ReleaseAsset<TAsset>(TAsset asset) where TAsset : class
        {
            if (Operate == null || !ReferenceEquals(Operate.AssetObj, asset))
            {
                Log.Error($"Cannot release asset '{Key}' because it does not match the provided asset.", LogTag, Log.PBBoxLoggerName);
                return false;
            }
            Operate.DecrementReferenceCount();
            return true;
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
            OnReferenceCountZero = null;
        }
    }
}