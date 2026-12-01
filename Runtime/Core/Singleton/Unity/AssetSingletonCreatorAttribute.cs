/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace PBBox.Core.Singletons.Unity
{
    /// <summary>
    /// 创建Unity 资源的的单例，例如ScriptableObject
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class AssetSingletonCreatorAttribute : CustomSingletonCreatorAttribute
    {
        /// <summary>
        /// 自动创建时使用Resources.Load从设置的路径加载资源
        /// </summary>
        /// <value></value>
        public string LoadFromResourcesPath { get; set; } = null;
        /// <summary>
        /// 自动创建时使用Addressable从设置的路径加载资源
        /// </summary>
        /// <value></value>
        public string LoadFromAddressableKey { get; set; } = null;

        public override T CreateInstance<T>(Type instanceType)
        {
            T asset = null;
            if (!string.IsNullOrEmpty(LoadFromResourcesPath))
            {
                asset = Resources.Load(LoadFromResourcesPath, instanceType) as T;
            }
            else if (!string.IsNullOrEmpty(LoadFromAddressableKey))
            {
                //Log.Debug($"Load AssetSingleton from Addressable:{LoadFromAddressableKey} Start.");
                asset = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<T>(LoadFromAddressableKey).WaitForCompletion();
                //Log.Debug($"Load AssetSingleton from Addressable:{LoadFromAddressableKey} Done.");
            }
            return asset;
        }
    }
}
#endif