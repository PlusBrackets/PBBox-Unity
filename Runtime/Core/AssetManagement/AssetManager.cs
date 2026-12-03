/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PBBox.Core.Events;
using PBBox.Core.Singletons;
using PBBox.Core.Timing;

namespace PBBox.Core.AssetManagement
{
    [SingletonPriority(-1)]
    internal sealed partial class PbAssetManager : IAssetManager, ISingletonCreateHandler, ISingletonDestroyHandler
    {
        // 当前资源管理器的卸载策略
        public AssetUnloadStrategy UnloadStrategy { get; private set; }
        // 待卸载的资源加载器列表
        private HashSet<IAssetLoader> _pendingUnloadList = new HashSet<IAssetLoader>();
        private HashSet<IAssetLoader> _removePendingUnloadList = new HashSet<IAssetLoader>();
        /// <summary>
        /// 当前帧已卸载的资源数量。
        /// </summary>
        private int _curUnloadedAssetCountOnFrame = 0;
        /// <summary>
        /// 上一次卸载更新的时间（毫秒）
        /// </summary>
        private double _lastUnloadUpdateTimeSec = 0;
        private EventSubscription _updateSubscription;

        void ISingletonCreateHandler.OnCreateAsSingleton()
        {
            // 预热加载器类型Map，确保在第一次使用时不会有性能损耗
            //WarmupLoaderTypeMap();
            //ReleaseStrategy = AssetReleaseStrategy.DefaultAuto;
            RegisterDefaultUnloadStrategy();
            RegisterLoaderFactories();
            _updateSubscription = PBEvents.OnFrameLateUpdate.Subscribe(OnUpdate, 100);
        }

        void ISingletonDestroyHandler.OnDestroyAsSingleton()
        {
            _updateSubscription.Dispose();
            // Unload all
            _pendingUnloadList.Clear();
            _removePendingUnloadList.Clear();
            _pendingUnloadList = null;
            _removePendingUnloadList = null;
            foreach (var container in _loaderContainers)
            {
                container.Dispose();
            }
            _loaderContainers.Clear();
            _loaderContainers = null;
        }

        partial void RegisterDefaultUnloadStrategy();
        partial void RegisterLoaderFactories();

        public AssetHandle2<TAsset> AcquireAsset<TAsset>(string key, int loadType) where TAsset : class
        {
            var loader = GetLoader(key, loadType);
            if (loader != null)
            {
                try
                {
                    var operate = loader.AcquireAsset<TAsset>();
                    return new AssetHandle2<TAsset>(operate);
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to acquire asset for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
                    return default;
                }
            }
            else
            {
                Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                return default;
            }
        }

        public AssetHandle2<IList<TAsset>> AcquireAssetList<TAsset>(string key, int loadType) where TAsset : class
        {
            var loader = GetLoader(key, loadType);
            if (loader != null)
            {
                try
                {
                    var operate = loader.AcquireAssetList<TAsset>();
                    return new AssetHandle2<IList<TAsset>>(operate);
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to acquire asset list for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
                    return default;
                }
            }
            else
            {
                Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                return default;
            }
        }

        public AssetHandle2<TAsset> AcquireAssetAsync<TAsset>(string key, int loadType, Action<TAsset> callBack = null) where TAsset : class
        {
            var loader = GetLoader(key, loadType);
            if (loader != null)
            {
                try
                {
                    var operate = loader.AcquireAssetAsync<TAsset>(callBack);
                    return new AssetHandle2<TAsset>(operate);
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to acquire asset asynchronously for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
                    return default;
                }
            }
            else
            {
                Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                return default;
            }
        }

        public AssetHandle2<IList<TAsset>> AcquireAssetListAsync<TAsset>(string key, int loadType, Action<IList<TAsset>> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class
        {
            var loader = GetLoader(key, loadType);
            if (loader != null)
            {
                try
                {
                    var operate = loader.AcquireAssetListAsync<TAsset>(onFinish, onLoadOne);
                    return new AssetHandle2<IList<TAsset>>(operate);
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to acquire asset list asynchronously for key '{key}': {ex.Message}", nameof(IAssetManager), Log.PBBoxLoggerName);
                    return default;
                }
            }
            else
            {
                Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
                return default;
            }
        }

        public void ReleaseAsset<TAsset>(string key, ref TAsset asset, int loadType) where TAsset : class
        {
            var loader = GetLoader(key, loadType);
            if (loader != null)
            {
                // 检查传入的asset是否与loader中加载的资源一致
                if (loader.CachedAsset as TAsset != asset)
                {
                    Log.Error($"The asset provided for release does not match the loaded asset for key '{key}'. Loader asset Type: {loader.CachedAsset?.GetType().Name}, Provided asset Type: {asset?.GetType().Name}", nameof(IAssetManager), Log.PBBoxLoggerName);
                    return;
                }
                asset = null;
                loader.ReleaseAsset();
                //尝试根据释放策略卸载资源
                TryUnloadAssetWithStrategy(loader);
            }
            else
            {
                Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
        }

        public void ReleaseAsset(string key, int loadType)
        {
            var loader = GetLoader(key, loadType);
            if (loader != null)
            {
                loader.ReleaseAsset();
                //尝试根据释放策略卸载资源
                TryUnloadAssetWithStrategy(loader);
            }
            else
            {
                Log.Error($"AssetLoader '{key}' not found.", nameof(IAssetManager), Log.PBBoxLoggerName);
            }
        }

        private void TryUnloadAssetWithStrategy(IAssetLoader loader)
        {
            if (loader.ReferenceCount > 0 || UnloadStrategy.IsManual)
            {
                //还有引用，或者是手动释放策略，不需要卸载
                return;
            }
            if (!loader.IsLoading)
            {
                if (UnloadStrategy.IsImmediate && !IsUnloadMaxCountReached())
                {
                    if (loader.TryUnloadAsset())
                    {
                        _pendingUnloadList.Remove(loader);
                        return;
                    }
                }
            }
            //资源未能正确卸载或未到卸载时机，加入待卸载列表
            _pendingUnloadList.Add(loader);
            return;
        }

        public void UnloadAllUnusedAssets()
        {
            foreach (var container in _loaderContainers)
            {
                foreach (var kvp in container.Loaders)
                {
                    var loader = kvp.Value;
                    if (loader != null && loader.ReferenceCount <= 0 && !loader.IsLoading)
                    {
                        if (loader.TryUnloadAsset())
                        {
                            _pendingUnloadList.Remove(loader);
                        }
                    }
                }
            }
        }

        public bool TryUnloadUnusedAsset(string key, int loadType)
        {
            var loader = GetLoader(key, loadType);
            if (loader != null && loader.ReferenceCount <= 0 && !loader.IsLoading)
            {
                if (loader.TryUnloadAsset())
                {
                    _pendingUnloadList.Remove(loader);
                    return true;
                }
            }
            return false;
        }

        public void SetUnloadStrategy(AssetUnloadStrategy strategy)
        {
            UnloadStrategy = strategy;
        }


        private bool IsUnloadMaxCountReached()
        {
            var maxUnloadCount = UnloadStrategy.MaxUnloadCountPerFrame;
            return maxUnloadCount > 0 && _curUnloadedAssetCountOnFrame >= maxUnloadCount;
        }

        private void OnUpdate(in FrameUpdateEvent ev)
        {
            var currentTimeSec = Clocks.StopwatchCached.Now;
            _curUnloadedAssetCountOnFrame = 0;
            if (currentTimeSec - _lastUnloadUpdateTimeSec < UnloadStrategy.IntervalSec)
            {
                //未到更新间隔，跳过本次卸载
                return;
            }
            if (_pendingUnloadList.Count > 0)
            {
                foreach (var loader in _pendingUnloadList)
                {
                    if (loader.ReferenceCount > 0)
                    {
                        //还有引用，不需要卸载
                        _removePendingUnloadList.Add(loader);
                        continue;
                    }
                    if (loader.IsLoading || loader.LastReleaseTime + UnloadStrategy.DelaySec > currentTimeSec)
                    {
                        //资源正在加载 或未到卸载时机，跳过卸载等待下次
                        continue;
                    }
                    if (!loader.TryUnloadAsset())
                    {
                        //资源卸载失败，等待下次
                        continue;
                    }
                    // 资源已成功卸载，加入移除列表
                    _removePendingUnloadList.Add(loader);
                    _curUnloadedAssetCountOnFrame++;
                    if (IsUnloadMaxCountReached())
                    {
                        break;
                    }
                }
                // 移除已成功卸载的资源加载器
                _pendingUnloadList.ExceptWith(_removePendingUnloadList);
                _removePendingUnloadList.Clear();
            }
            if (IsUnloadMaxCountReached() && _pendingUnloadList.Count > 0)
            {
                //超过最大卸载数量，且仍有待卸载资源，使下次卸载在下一帧立即进行
                _lastUnloadUpdateTimeSec = 0;
            }
            else
            {
                _lastUnloadUpdateTimeSec = currentTimeSec;
            }
        }
    }
}