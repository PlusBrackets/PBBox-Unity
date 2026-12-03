/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using System.Runtime.CompilerServices;

namespace PBBox.Core.AssetManagement.Unity
{
    [AssetLoaderAssign(AssetLoadType.Resources, -1)]
    public class ResourcesAssetLoaderNew : AssetLoaderNew
    {
        protected override string LogTag => "ResourcesLoader";

        public ResourcesAssetLoaderNew(string key) : base(key)
        {
        }

        protected override AssetOperate<T> CreateOperate<T>()
        {
            return new AssetOperate<T>();
        }


        protected override TAsset LoadAsset<TAsset>()
        {
            return Resources.Load(Key, typeof(TAsset)) as TAsset;
        }

        protected override IList<TAsset> LoadAssetList<TAsset>()
        {
            var array = Resources.LoadAll(Key, typeof(TAsset));
            return ConvertToList<TAsset>(array);
        }

        protected override void LoadAssetAsync<TAsset>(System.Action<TAsset> onFinish)
        {
            Resources.LoadAsync(Key, typeof(TAsset)).completed += (op) =>
            {
                if (op is ResourceRequest request)
                {
                    onFinish?.Invoke(request.asset as TAsset);
                }
                else
                {
                    onFinish?.Invoke(default);
                }
            };
        }

        protected override void LoadAssetListAsync<TAsset>(System.Action<IList<TAsset>> onFinish, System.Action<TAsset> onLoadOne)
        {
            Log.Warning("Resources API does not support async loading for multiple assets.", LogTag, Log.PBBoxLoggerName);
            var array = Resources.LoadAll(Key, typeof(TAsset));
            var result = ConvertToList<TAsset>(array);
            if (onLoadOne != null)
            {
                foreach (var asset in result)
                {
                    onLoadOne.Invoke(asset);
                }
            }
            onFinish?.Invoke(result);
        }
        
        protected override bool UnloadAsset()
        {
            if (IsAssetVaild())
            {
                var cachedAsset = CachedAsset;
                if (cachedAsset is Object asset)
                {
                    TryUnloadAsset(asset);
                }
                else if (cachedAsset is IList assetList)
                {
                    foreach (var item in assetList)
                    {
                        TryUnloadAsset(item);
                    }
                }
            }
            return true;
        }

        protected void TryUnloadAsset(object asset)
        {
            if (asset is GameObject || asset is Component)
            {
                return;
            }
            else if (asset is Object unityObject)
            {
                Resources.UnloadAsset(unityObject);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool IsAssetVaild()
        {
            return base.IsAssetVaild() && IsAssetVaildUnity();
        }

        protected override void OnDispose()
        {
            if (!TryUnloadAsset())
            {
                //TODO 卸载失败，等待或强制Unload
            }
        }
    }
}
#endif