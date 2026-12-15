/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using PBBox.Core.Events;
using PBBox.Core.Singletons;
using PBBox.Core.Timing;

namespace PBBox.Core.AssetManagement
{
    [SingletonPriority(-1)]
    internal sealed partial class AssetManager : IAssetManager, ISingletonCreateHandler, ISingletonDestroyHandler
    {
        private EventSubscription _updateSubscription;

        void ISingletonCreateHandler.OnCreateAsSingleton()
        {
            // 预热加载器类型Map，确保在第一次使用时不会有性能损耗
            //WarmupLoaderTypeMap();
            //ReleaseStrategy = AssetReleaseStrategy.DefaultAuto;
            SetUnloadStrategy(PBBoxSettings.AssetManagerDefaultUnloadStrategy);
            RegisterLoaderFactories();
            _updateSubscription = FrameUpdateEvents.OnLateUpdateInternal.Subscribe(OnUnloadUpdate, 100);
        }

        void ISingletonDestroyHandler.OnDestroyAsSingleton()
        {
            _updateSubscription.Dispose();
            // Unload all
            foreach (var container in _loaderContainers)
            {
                container.Dispose();
            }
            _loaderContainers = null;
            _pendingUnloadList = null;
            _removePendingUnloadList = null;
        }

        partial void RegisterLoaderFactories();

        public AssetHandle<TAsset> AcquireAsset<TAsset>(AssetKey key) where TAsset : class
        {
            AssetHandle<TAsset> handle = default;
            try
            {
                var loader = GetLoader(key);
                if (loader != null)
                {
                    var operate = loader.AcquireAsset<TAsset>();
                    handle = new AssetHandle<TAsset>(operate);
                }
                else
                {
                    handle = new AssetHandle<TAsset>(new Exception($"AssetLoader '{key}' not found."));
                    Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                }
            }
            catch (Exception ex)
            {
                handle = new AssetHandle<TAsset>(ex);
                Log.Error($"Failed to acquire asset for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
            return handle;
        }

        public AssetHandle<IList<TAsset>> AcquireAssetList<TAsset>(AssetKey key) where TAsset : class
        {
            AssetHandle<IList<TAsset>> handle = default;
            try
            {
                var loader = GetLoader(key);
                if (loader != null)
                {
                    var operate = loader.AcquireAssetList<TAsset>();
                    handle = new AssetHandle<IList<TAsset>>(operate);
                }
                else
                {
                    handle = new AssetHandle<IList<TAsset>>(new Exception($"AssetLoader '{key}' not found."));
                    Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                }
            }
            catch (Exception ex)
            {
                handle = new AssetHandle<IList<TAsset>>(ex);
                Log.Error($"Failed to acquire asset list for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
            return handle;
        }

        public AssetHandle<TAsset> AcquireAssetAsync<TAsset>(AssetKey key, Action<AssetHandle<TAsset>> onCompleted = null) where TAsset : class
        {
            AssetHandle<TAsset> handle = default;
            try
            {
                var loader = GetLoader(key);
                if (loader != null)
                {
                    var operate = loader.AcquireAssetAsync<TAsset>();
                    handle = new AssetHandle<TAsset>(operate);
                    if (operate.IsDone)
                    {
                        try
                        {
                            onCompleted?.Invoke(handle);
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"Error invoking onFinish for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
                        }
                    }
                    else if (onCompleted != null)
                    {
                        operate.OnLoadCompleted += onCompleted;
                    }
                    return handle;

                }
                else
                {
                    handle = new AssetHandle<TAsset>(new Exception($"AssetLoader '{key}' not found."));
                    Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                }
            }
            catch (Exception ex)
            {
                handle = new AssetHandle<TAsset>(ex);
                Log.Error($"Failed to acquire asset asynchronously for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
            // 失败的情况下也调用 onCompleted
            try
            {
                onCompleted?.Invoke(handle);
            }
            catch (Exception ex)
            {
                Log.Error($"Error invoking onFinish for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
            return handle;
        }

        public AssetHandle<IList<TAsset>> AcquireAssetListAsync<TAsset>(AssetKey key, Action<AssetHandle<IList<TAsset>>> onCompleted = null, Action<TAsset> onLoadOne = null) where TAsset : class
        {
            AssetHandle<IList<TAsset>> handle = default;
            try
            {
                var loader = GetLoader(key);
                if (loader != null)
                {
                    var operate = loader.AcquireAssetListAsync<TAsset>(onLoadOne);
                    handle = new AssetHandle<IList<TAsset>>(operate);
                    if (operate.IsDone)
                    {
                        // 如果已经完成，立即调用 onCompleted
                        InvokeonCompletedSafe(handle, onCompleted, key);
                    }
                    else if (onCompleted != null)
                    {
                        operate.OnLoadCompleted += onCompleted;
                    }
                    return handle;

                }
                else
                {
                    handle = new AssetHandle<IList<TAsset>>(new Exception($"AssetLoader '{key}' not found."));
                    Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                }
            }
            catch (Exception ex)
            {
                handle = new AssetHandle<IList<TAsset>>(ex);
                Log.Error($"Failed to acquire asset list asynchronously for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
            // 失败的情况下也调用 onCompleted
            InvokeonCompletedSafe(handle, onCompleted, key);
            return handle;
        }

        private void InvokeonCompletedSafe<T>(AssetHandle<T> handle, Action<AssetHandle<T>> onCompleted, AssetKey key) where T : class
        {
            try
            {
                onCompleted?.Invoke(handle);
            }
            catch (Exception ex)
            {
                Log.Error($"Error invoking onCompleted for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
        }

        public bool ReleaseAsset<T>(AssetKey key, T asset) where T : class
        {
            var loader = GetLoader(key);
            if (loader == null)
            {
                Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                return false;
            }
            return loader.ReleaseAsset(asset);
        }

        public bool ReleaseAsset<T>(ref AssetHandle<T> handle) where T : class
        {
            if (!handle.Release())
            {
                return false;
            }
            return true;
        }

        public bool ReleaseAsset(ref AssetHandle handle)
        {
            if (!handle.Release())
            {
                return false;
            }
            return true;
        }
    }
}