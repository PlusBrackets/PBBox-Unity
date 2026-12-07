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
        internal IAssetOperate Operate { get; private set; }
        public AssetKey Key { get; protected set; } = default;
        public object CachedAsset => Operate?.AssetObj;
        public int ReferenceCount => Operate?.ReferenceCount ?? 0;
        public double LastReleaseTime => Operate?.LastReleaseTime ?? 0.0;
        public bool IsLoading => Operate != null && Operate.Status == AssetOperateStatus.Loading;
        public bool IsDisposed { get; private set; } = false;
        protected abstract string LogTag { get; }

        public event Action<IAssetLoader, IAssetOperate> OnReferenceCountToZero;

        public AssetLoaderBase(AssetKey key)
        {
            Key = key;
        }

        protected abstract AssetOperate<T> CreateOperate<T>() where T : class;
        protected abstract TAsset LoadAsset<TAsset>() where TAsset : class;
        protected abstract IList<TAsset> LoadAssetList<TAsset>() where TAsset : class;
        protected abstract void LoadAssetAsync<TAsset>(Action<TAsset,Exception> onFinish) where TAsset : class;
        protected abstract void LoadAssetListAsync<TAsset>(Action<IList<TAsset>, Exception> onFinish, Action<TAsset> onLoadOne) where TAsset : class;
        protected abstract bool UnloadAsset();
        protected abstract void OnDispose();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual bool IsAssetValid()
        {
            return CachedAsset != null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private AssetOperate<T> GetOrCreateValidOperate<T>() where T : class
        {
            AssetOperate<T> op = null;
            if (Operate == null || Operate.IsDisposed || Operate.Status == AssetOperateStatus.Failed 
                || (Operate.Status == AssetOperateStatus.Success && !Operate.IsAssetValid))
            {
                Operate?.Dispose();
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

        public IAssetOperate<TAsset> GetOperate<TAsset>() where TAsset : class
        {
            return Operate as AssetOperate<TAsset>;
        }

        public IAssetOperate GetOperate()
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


        public IAssetOperate<TAsset> AcquireAsset<TAsset>() where TAsset : class
        {
            var op = GetOrCreateValidOperate<TAsset>();
            op.IncrementReferenceCount();
            if (!op.IsDone)
            {
                // 是否在异步加载中途进行加载
                bool isloadInAsyncLoading = op.Status == AssetOperateStatus.Loading;
                op.TrySetLoadStart();
                // 即使有异步正在加载，也调用同步处理，若不支持应由LoadAsset抛出异常
                TAsset asset = null;
                try
                {
                    asset = LoadAsset<TAsset>();
                }
                catch (Exception ex)
                {
                    if (!isloadInAsyncLoading)
                    {
                        // 同步加载发生异常，设置加载完成状态
                        op.TrySetLoadComplete(asset, ex);
                    }
                    else
                    {
                        // 异步加载中发生异常，回滚引用计数
                        op.DecrementReferenceCount();
                    }
                    throw;
                }
                op.TrySetLoadComplete(asset, asset != null ? null : new Exception("Failed to load asset."));
            }
            return op;
        }

        public IAssetOperate<IList<TAsset>> AcquireAssetList<TAsset>() where TAsset : class
        {
            var op = GetOrCreateValidOperate<IList<TAsset>>();
            op.IncrementReferenceCount();
            if (!op.IsDone)
            {
                bool isloadInAsyncLoading = op.Status == AssetOperateStatus.Loading;
                op.TrySetLoadStart();
                // 即使有异步正在加载，也调用同步处理，若不支持应由LoadAssetList抛出异常
                IList<TAsset> assetList = null;
                try
                {
                    assetList = LoadAssetList<TAsset>();
                }
                catch(Exception ex)
                {
                    if (!isloadInAsyncLoading)
                    {
                        op.TrySetLoadComplete(null, ex);
                    }
                    else
                    {
                        op.DecrementReferenceCount();
                    }
                    throw;
                }
                op.TrySetLoadComplete(assetList, assetList != null ? null : new Exception("Failed to load asset list."));
            }
            return op;
        }

        public IAssetOperate<TAsset> AcquireAssetAsync<TAsset>() where TAsset : class
        {
            var op = GetOrCreateValidOperate<TAsset>();
            op.IncrementReferenceCount();
            if (op.IsDone)
            {
                return op;
            }
            if (op.Status != AssetOperateStatus.Loading)
            {
                op.TrySetLoadStart();
                try
                {
                    LoadAssetAsync<TAsset>((asset, ex) => op.TrySetLoadComplete(asset, asset == null ? ex ?? new Exception("Failed to load asset.") : ex));
                }
                catch(Exception ex)
                {
                    op.TrySetLoadComplete(null, ex);
                    throw;
                }
            }
            return op;
        }

        public IAssetOperate<IList<TAsset>> AcquireAssetListAsync<TAsset>(Action<TAsset> onLoadOne = null) where TAsset : class
        {
            var op = GetOrCreateValidOperate<IList<TAsset>>();
            op.IncrementReferenceCount();
            if (op.IsDone)
            {
                // 如果已完成且成功，调用onLoadOne
                InvokeListLoadOne(op.Asset, onLoadOne);
                return op;
            }
            if (op.Status != AssetOperateStatus.Loading)
            {
                op.TrySetLoadStart();
                try
                {
                    LoadAssetListAsync<TAsset>((asset, ex) => op.TrySetLoadComplete(asset, asset == null ? ex ?? new Exception("Failed to load asset list.") : ex), onLoadOne);
                }
                catch (Exception ex)
                {
                    op.TrySetLoadComplete(null, ex);
                    throw;
                }
            }
            else if (onLoadOne != null)
            {
                //若还在加载，则在加载完成后调用onLoadOne
                op.OnLoadCompleted += handle =>
                {
                    InvokeListLoadOne(handle.Asset, onLoadOne);
                };
            }
            //正在加载
            return op;
        }

        protected void InvokeListLoadOne<TAsset>(IList<TAsset> list, Action<TAsset> onLoadOne) where TAsset : class
        {
            if (list != null && onLoadOne != null)
            {
                foreach (var item in list)
                {
                    try
                    {
                        onLoadOne(item);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"Error occurred while invoking onLoadOne: {ex}", nameof(IAssetManager), Log.PBBoxLoggerName);
                    }
                }
            }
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

        public bool ReleaseAsset<T>(T asset) where T : class
        {
            if (Operate == null || asset == null || !ReferenceEquals(Operate.AssetObj, asset))
            {
                return false;
            }
            Operate.DecrementReferenceCount();
            return true;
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
            Key = default;
            OnReferenceCountToZero = null;
        }
    }
}