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
        string Key { get; }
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
        /// 资源是否有效
        /// </summary>
        /// <returns></returns>
        bool IsAssetVaild();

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
        /// 释放资源对象的引用计数
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <param name="asset"></param>
        void ReleaseAsset();
        void ReleaseAsset<TAsset>(TAsset asset) where TAsset : class;
        /// <summary>
        /// 释放资源
        /// </summary>
        bool TryUnloadAsset();

    }
}