/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using PBBox.Core.Events;
using PBBox.Core.Timing;

namespace PBBox.Core.AssetManagement
{
    internal sealed partial class AssetManager 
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

        private void OnLoaderRefCountToZero(IAssetLoader loader, IAssetOperate operate)
        {
            TryUnloadAssetWithStrategy(loader);
        }

        private void TryUnloadAssetWithStrategy(IAssetLoader loader)
        {
            if (loader.ReferenceCount > 0 || UnloadStrategy.IsManual)
            {
                //还有引用，或者是手动释放策略，或未加载成功，不需要卸载
                return;
            }
            if (!loader.IsLoading)
            {
                if (UnloadStrategy.IsImmediate && !IsUnloadMaxCountReached())
                {
                    if (loader.TryUnloadAsset())
                    {
                        _pendingUnloadList.Remove(loader);
                        _curUnloadedAssetCountOnFrame++;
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

        public bool TryUnloadUnusedAsset(AssetKey key)
        {
            var loader = GetLoader(key);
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

        private void OnUnloadUpdate(in FrameUpdateEvent ev)
        {
            var currentTimeSec = Clocks.StopwatchCached.Now;
            if (currentTimeSec - _lastUnloadUpdateTimeSec < UnloadStrategy.IntervalSec)
            {
                //未到更新间隔，跳过本次卸载
                _curUnloadedAssetCountOnFrame = 0;
                return;
            }
            if (_pendingUnloadList.Count > 0)
            {
                foreach (var loader in _pendingUnloadList)
                {
                    if (IsUnloadMaxCountReached())
                    {
                        break;
                    }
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
            _curUnloadedAssetCountOnFrame = 0;
        }
    }
}