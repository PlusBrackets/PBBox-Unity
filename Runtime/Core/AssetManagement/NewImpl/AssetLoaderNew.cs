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
        public string Key { get; protected set; } = null;
        public int ReferenceCount => Operate?.ReferenceCount ?? 0;
        public double LastReleaseTime => Operate?.LastReleaseTime ?? 0.0;
        //protected Task _loadingTask = null;
        public bool IsLoading => Operate?.IsLoading ?? false;

        public object CachedAsset => Operate?.AssetObj;
        protected bool IsDisposed { get; private set; } = false;
        protected abstract string LogTag { get; }

        internal IAssetOperate Operate { get; private set; }

        public AssetLoaderNew(string key)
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
        public virtual bool IsAssetVaild()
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IAssetOperate<TAsset> AcquireAsset<TAsset>() where TAsset : class
        {
            //return AcquireAssetInternal<TAsset, TAsset>();
            var op = GetOrCreateAssetOperateForAcquire<TAsset>();
            if (op.IsDone && IsAssetVaild())
            {
                return op;
            }
            if (!op.IsLoading)
            {
                op.ResetAndStartLoad();
            }
            // 即使有异步正在加载，也调用同步处理，若不支持应由LoadAsset抛出异常
            var asset = LoadAsset<TAsset>();
            op.SetLoadComplete(asset);
            return op;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IAssetOperate<IList<TAsset>> AcquireAssetList<TAsset>() where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<IList<TAsset>>();
            if (op.IsDone && IsAssetVaild())
            {
                return op;
            }
            if (!op.IsLoading)
            {
                op.ResetAndStartLoad();
            }
            // 即使有异步正在加载，也调用同步处理，若不支持应由LoadAssetList抛出异常
            var assetList = LoadAssetList<TAsset>();
            op.SetLoadComplete(assetList);
            return op;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IAssetOperate<TAsset> AcquireAssetAsync<TAsset>(Action<TAsset> onFinish = null) where TAsset : class
        {
            //return AcquireAssetAsyncInternal<TAsset, TAsset>(onFinish, null);
            var op = GetOrCreateAssetOperateForAcquire<TAsset>();
            if (op.IsDone && IsAssetVaild() || op.IsLoading)
            {
                onFinish?.Invoke(op.Asset);
                return op;
            }
            op.ResetAndStartLoad();
            LoadAssetAsync<TAsset>(asset =>
            {
                if (!op.IsDone && op.IsLoading)
                {
                    op.SetLoadComplete(asset);
                }
                onFinish?.Invoke(asset);
            });
            return op;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IAssetOperate<IList<TAsset>> AcquireAssetListAsync<TAsset>(Action<IList<TAsset>> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class
        {
            var op = GetOrCreateAssetOperateForAcquire<IList<TAsset>>();
            if (op.IsDone && IsAssetVaild() || op.IsLoading)
            {
                onFinish?.Invoke(op.Asset);
                return op;
            }
            op.ResetAndStartLoad();
            LoadAssetListAsync<TAsset>(assetList =>
            {
                if (!op.IsDone && op.IsLoading)
                {
                    op.SetLoadComplete(assetList);
                }
                onFinish?.Invoke(assetList);
            }, onLoadOne);
            return op;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReleaseAsset()
        {
            (Operate as IAssetRefCountOperate)?.DecreaseReference();
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReleaseAsset<TAsset>(TAsset asset) where TAsset : class
        {
            var operate = Operate as IAssetOperate<TAsset>;
            if (operate == null || operate.Asset != asset)
            {
                Log.Error($"Cannot release asset '{Key}' because it does not match the provided asset.", LogTag, Log.PBBoxLoggerName);
                return;
            }
            ReleaseAsset();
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
                Operate?.Dispose();
                Operate = null;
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
            Operate?.Dispose();
            Operate = null;
            Key = null;
        }

    }
}