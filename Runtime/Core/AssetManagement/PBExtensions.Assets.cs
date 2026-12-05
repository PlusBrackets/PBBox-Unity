/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using PBBox.Core.AssetManagement;
using System;
using System.Collections.Generic;

namespace PBBox
{
    public static partial class PBExtensions
    {

        /// <summary>
        /// 释放资源，成功则将asset置为null
        /// </summary>
        /// <typeparam name="T">T应该是TAsset或者IList&lt;TAsset&gt;</typeparam>
        public static bool ReleaseAsset<T>(this IAssetManager manager, AssetKey key, ref T asset) where T : class
        {
            if (manager.ReleaseAsset(key, asset))
            {
                asset = null;
                return true;
            }
            return false;
        }

        #region string-int to Asset Key
        /// <summary>
        /// 获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<TAsset> AcquireAsset<TAsset>(this IAssetManager manager, string key, int loadType) where TAsset : class
            => manager.AcquireAsset<TAsset>(new AssetKey(key, loadType));

        /// <summary>
        /// 获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<IList<TAsset>> AcquireAssets<TAsset>(this IAssetManager manager, string key, int loadType) where TAsset : class
            => manager.AcquireAssetList<TAsset>(new AssetKey(key, loadType));

        /// <summary>
        /// 异步获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<TAsset> AcquireAssetAsync<TAsset>(this IAssetManager manager, string key, int loadType, Action<AssetHandle<TAsset>> onCompleted = null) where TAsset : class
            => manager.AcquireAssetAsync<TAsset>(new AssetKey(key, loadType), onCompleted);

        /// <summary>
        /// 异步获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<IList<TAsset>> AcquireAssetsAsync<TAsset>(this IAssetManager manager, string key, int loadType, Action<AssetHandle<IList<TAsset>>> onCompleted = null, Action<TAsset> onLoadOne = null) where TAsset : class
            => manager.AcquireAssetListAsync<TAsset>(new AssetKey(key, loadType), onCompleted, onLoadOne);

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <typeparam name="T">T应该是TAsset或者IList&lt;TAsset&gt;</typeparam>
        public static bool ReleaseAsset<T>(this IAssetManager manager, string key, T asset, int loadType) where T : class
            => manager.ReleaseAsset<T>(new AssetKey(key, loadType), asset);

        /// <summary>
        /// 手动卸载指定key的资源对象
        /// </summary>
        public static bool TryUnloadUnusedAsset(this IAssetManager manager, string key, int loadType)
            => manager.TryUnloadUnusedAsset(new AssetKey(key, loadType));
            
        /// <summary>
        /// 释放资源，成功则将asset置为null
        /// </summary>
        /// <typeparam name="T">T应该是TAsset或者IList&lt;TAsset&gt;</typeparam>
        public static bool ReleaseAsset<T>(this IAssetManager manager, string key, ref T asset, int loadType) where T : class
        {
            if (manager.ReleaseAsset(new AssetKey(key, loadType), asset))
            {
                asset = null;
                return true;
            }
            return false;
        }

        #endregion

        #region string-AssetLoadType to Asset Key
        /// <summary>
        /// 获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<TAsset> AcquireAsset<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType = AssetLoadType.Default) where TAsset : class
            => manager.AcquireAsset<TAsset>(new AssetKey(key, loadType));

        /// <summary>
        /// 获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<IList<TAsset>> AcquireAssetList<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType = AssetLoadType.Default) where TAsset : class
            => manager.AcquireAssetList<TAsset>(new AssetKey(key, loadType));

        /// <summary>
        /// 异步获取Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<TAsset> AcquireAssetAsync<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType = AssetLoadType.Default, Action<AssetHandle<TAsset>> onCompleted = null) where TAsset : class
            => manager.AcquireAssetAsync<TAsset>(new AssetKey(key, loadType), onCompleted);

        /// <summary>
        /// 异步获取key下的多个Asset并增加引用次数，如果未加载则先加载再返回
        /// </summary>
        public static AssetHandle<IList<TAsset>> AcquireAssetListAsync<TAsset>(this IAssetManager manager, string key, AssetLoadType loadType = AssetLoadType.Default, Action<AssetHandle<IList<TAsset>>> onCompleted = null, Action<TAsset> onLoadOne = null) where TAsset : class
            => manager.AcquireAssetListAsync<TAsset>(new AssetKey(key, loadType), onCompleted, onLoadOne);

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <typeparam name="T">T应该是TAsset或者IList&lt;TAsset&gt;</typeparam>
        public static bool ReleaseAsset<T>(this IAssetManager manager, string key, T asset, AssetLoadType loadType = AssetLoadType.Default) where T : class
            => manager.ReleaseAsset<T>(new AssetKey(key, loadType), asset);

        /// <summary>
        /// 手动卸载指定key的资源对象
        /// </summary>
        public static bool TryUnloadUnusedAsset(this IAssetManager manager, string key, AssetLoadType loadType = AssetLoadType.Default)
            => manager.TryUnloadUnusedAsset(new AssetKey(key, loadType));

        /// <summary>
        /// 释放资源，成功则将asset置为null
        /// </summary>
        /// <typeparam name="T">T应该是TAsset或者IList&lt;TAsset&gt;</typeparam>
        public static bool ReleaseAsset<T>(this IAssetManager manager, string key, ref T asset, AssetLoadType loadType = AssetLoadType.Default) where T : class
        {
            if (manager.ReleaseAsset(new AssetKey(key, loadType), asset))
            {
                asset = null;
                return true;
            }
            return false;
        }

        #endregion
        
    }
}