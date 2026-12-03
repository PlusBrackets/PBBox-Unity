/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using PBBox.Core.AssetManagement;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PBBox
{
    public static partial class PBExtensions
    {
        #region Asset Key
        /// <summary>
        /// 获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <param name="manager"></param>
        /// <param name="assetKey"></param>
        /// <returns></returns>
        public static TAsset AcquireAsset<TAsset>(this IAssetManager manager, AssetKey assetKey) where TAsset : class
            => manager.AcquireAsset<TAsset>(assetKey.Key, (int)assetKey.LoadType).Asset;

        /// <summary>
        /// 获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <param name="manager"></param>
        /// <param name="assetKey"></param>
        /// <returns></returns>
        public static IList<TAsset> AcquireAssets<TAsset>(this IAssetManager manager, AssetKey assetKey) where TAsset : class
            => manager.AcquireAssetList<TAsset>(assetKey.Key, (int)assetKey.LoadType).Asset;

        /// <summary>
        /// 异步获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <param name="manager"></param>
        /// <param name="assetKey"></param>
        /// <param name="callBack"></param>
        /// <returns></returns>
        public static Task<TAsset> AcquireAssetAsync<TAsset>(this IAssetManager manager, AssetKey assetKey, System.Action<TAsset> callBack = null) where TAsset : class
            => manager.AcquireAssetAsync<TAsset>(assetKey.Key, (int)assetKey.LoadType, callBack).Task;

        /// <summary>
        /// 异步获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        /// <typeparam name="TAsset"></typeparam>
        /// <param name="manager"></param>
        /// <param name="assetKey"></param>
        /// <param name="callBack"></param>
        /// <returns></returns>
        public static Task<IList<TAsset>> AcquireAssetsAsync<TAsset>(this IAssetManager manager, AssetKey assetKey, System.Action<IList<TAsset>> callBack = null) where TAsset : class
            => manager.AcquireAssetListAsync<TAsset>(assetKey.Key, (int)assetKey.LoadType, callBack).Task;

        /// <summary>
        /// 释放资源对象的引用计数，如果引用计数为0，则根据卸载策略进行资源卸载
        /// </summary>
        /// <typeparam name="TAssetOrAssets">Asset类型或者List<TAsset></typeparam>
        /// <param name="manager"></param>
        /// <param name="assetKey"></param>
        /// <param name="asset"></param>
        public static void ReleaseAsset<TAssetOrAssets>(this IAssetManager manager, AssetKey assetKey, ref TAssetOrAssets asset) where TAssetOrAssets : class
            => manager.ReleaseAsset<TAssetOrAssets>(assetKey.Key, ref asset, (int)assetKey.LoadType);

        /// <summary>
        /// 释放资源对象的引用计数，如果引用计数为0，则根据卸载策略进行资源卸载
        /// </summary>
        /// <param name="manager"></param>
        /// <param name="assetKey"></param>
        public static void ReleaseAsset(this IAssetManager manager, AssetKey assetKey)
            => manager.ReleaseAsset(assetKey.Key, (int)assetKey.LoadType);

        #endregion

        #region Asset LoadType
        /// <summary>
        /// 获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static TAsset AcquireAsset<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType) where TAsset : class
            => manager.AcquireAsset<TAsset>(key, (int)loadType).Asset;

        /// <summary>
        /// 获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static IList<TAsset> AcquireAssetList<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType) where TAsset : class
            => manager.AcquireAssetList<TAsset>(key, (int)loadType).Asset;

        /// <summary>
        /// 异步获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static Task<TAsset> AcquireAssetAsync<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType, Action<TAsset> callBack = null) where TAsset : class
            => manager.AcquireAssetAsync(key, (int)loadType, callBack).Task;

        /// <summary>
        /// 异步获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static Task<IList<TAsset>> AcquireAssetListAsync<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType, Action<IList<TAsset>> onFinish = null, Action<TAsset> onLoadOne = null) where TAsset : class
            => manager.AcquireAssetListAsync(key, (int)loadType, onFinish, onLoadOne).Task;

        /// <summary>
        /// 释放资源对象的引用计数，如果引用计数为0，则根据卸载策略进行资源卸载
        /// </summary>
        public static void ReleaseAsset<TAsset>(this IAssetManager manager, string key, ref TAsset asset, AssetLoadType loadType) where TAsset : class
            => manager.ReleaseAsset(key, ref asset, (int)loadType);

        /// <summary>
        /// 释放资源对象的引用计数，如果引用计数为0，则根据卸载策略进行资源卸载
        /// </summary>
        public static void ReleaseAsset(this IAssetManager manager, string key, AssetLoadType loadType)
            => manager.ReleaseAsset(key, (int)loadType);

        /// <summary>
        /// 手动卸载指定key的资源对象
        /// </summary>
        /// <param name="key"></param>
        /// <param name="loadType"></param>
        /// <returns></returns>
        public static bool TryUnloadUnusedAsset(this IAssetManager manager, string key, AssetLoadType loadType)
            => manager.TryUnloadUnusedAsset(key, (int)loadType);
            
        #endregion
    }
}