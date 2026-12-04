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


        /// <summary>
        /// 获取资源对象，并增加引用计数。
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <returns></returns>
        IAssetOperate<TAsset> AcquireAsset<TAsset>() where TAsset : class;
        /// <summary>
        /// 获取资源对象，并增加引用计数。
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <param name="callback"></param>
        /// <returns></returns>
        IAssetOperate<IList<TAsset>> AcquireAssetList<TAsset>() where TAsset : class;
        /// <summary>
        /// 异步获取资源对象，并增加引用计数。
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <returns></returns>
        IAssetOperate<TAsset> AcquireAssetAsync<TAsset>(Action<TAsset> onLoadFinish) where TAsset : class;
        /// <summary>
        /// 获取所有资源对象，并增加引用计数。
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <param name="callback"></param>
        /// <returns></returns>
        IAssetOperate<IList<TAsset>> AcquireAssetListAsync<TAsset>(Action<IList<TAsset>> onLoadFinish, Action<TAsset> onLoadOne) where TAsset : class;

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <typeparam name="T">T应该是TAsset或者IList&lt;TAsset&gt;</typeparam>
        bool ReleaseAsset<T>(T asset) where T : class;

        /// <summary>
        /// 尝试卸载资源
        /// </summary>
        bool TryUnloadAsset();

    }
}