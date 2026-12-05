/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

namespace PBBox.Core.AssetManagement
{

    public interface IAssetLoader : IDisposable
    {
        /// <summary>
        /// 当前资源Key
        /// </summary>
        AssetKey Key { get; }
        /// <summary>
        /// 引用计数
        /// </summary>
        int ReferenceCount { get; }
        /// <summary>
        /// 最后一次释放时间（毫秒）
        /// </summary>
        double LastReleaseTime { get; }
        /// <summary>
        /// 是否正在加载
        /// </summary>
        bool IsLoading { get; }
        /// <summary>
        /// 直接获得缓存的资源对象
        /// </summary>
        object CachedAsset { get; }
        /// <summary>
        /// 当资源的引用计数减少到零时触发
        /// </summary>
        public event Action<IAssetLoader, IAssetOperate> OnReferenceCountToZero;

        /// <summary>
        /// 资源是否有效
        /// </summary>
        /// <returns></returns>
        bool IsAssetValid();

        IAssetOperate<TAsset> GetOperate<TAsset>() where TAsset : class;
        IAssetOperate GetOperate();

        /// <summary>
        /// 获取资源对象，并增加引用计数
        /// </summary>
        IAssetOperate<TAsset> AcquireAsset<TAsset>() where TAsset : class;
        /// <summary>
        /// 获取资源对象，并增加引用计数
        /// </summary>
        IAssetOperate<IList<TAsset>> AcquireAssetList<TAsset>() where TAsset : class;
        /// <summary>
        /// 异步获取资源对象，并增加引用计数
        /// </summary>
        IAssetOperate<TAsset> AcquireAssetAsync<TAsset>() where TAsset : class;
        /// <summary>
        /// 获取所有资源对象，并增加引用计数
        /// </summary>
        IAssetOperate<IList<TAsset>> AcquireAssetListAsync<TAsset>(Action<TAsset> onLoadOne) where TAsset : class;

        /// <summary>
        /// 尝试释放资源，如asset和当前缓存的资源相同，成功，减少引用计数
        /// </summary>
        /// <typeparam name="T"></typeparam>
        bool ReleaseAsset<T>(T asset) where T : class;
        /// <summary>
        /// 尝试卸载资源
        /// </summary>
        bool TryUnloadAsset();

    }
}