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
    public class ResourcesAssetLoader : AssetLoaderBase
    {
        protected override string LogTag => "ResourcesLoader";

        public ResourcesAssetLoader(AssetKey key) : base(key)
        {
        }

        protected override AssetOperate<T> CreateOperate<T>()
        {
            return new AssetOperate<T>(Key);
        }


        protected override TAsset LoadAsset<TAsset>()
        {
            return Resources.Load(Key.Path, typeof(TAsset)) as TAsset;
        }

        protected override IList<TAsset> LoadAssetList<TAsset>()
        {
            var array = Resources.LoadAll(Key.Path, typeof(TAsset));
            return ConvertToList<TAsset>(array);
        }

        protected override void LoadAssetAsync<TAsset>(System.Action<TAsset, System.Exception> onFinish)
        {
            Resources.LoadAsync(Key.Path, typeof(TAsset)).completed += (op) =>
            {
                if (op is ResourceRequest request)
                {
                    if (IsDisposed)
                    {
                        onFinish?.Invoke(default, new System.Exception("Resource loader disposed."));
                        TryUnloadAssetInternal(request.asset);
                    }
                    else
                    {
                        var asset = request.asset as TAsset;
                        if (asset == null)
                        {
                            onFinish?.Invoke(default, new System.Exception("Resource not found."));
                        }
                        else
                        {
                            onFinish?.Invoke(asset, null);
                        }
                    }
                }
                else
                {
                    onFinish?.Invoke(default, new System.Exception("ResourceRequest failed."));
                }
            };
        }

        protected override void LoadAssetListAsync<TAsset>(System.Action<IList<TAsset>, System.Exception> onFinish, System.Action<TAsset> onLoadOne)
        {
            Log.Warning("Resources API does not support async loading for multiple assets.", LogTag, Log.PBBoxLoggerName);
            var array = Resources.LoadAll(Key.Path, typeof(TAsset));
            var result = ConvertToList<TAsset>(array);
            if (onLoadOne != null)
            {
                foreach (var asset in result)
                {
                    onLoadOne.Invoke(asset);
                }
            }
            if (result == null)
            {
                onFinish?.Invoke(null, new System.Exception("Resource not found."));
            }
            else
            {
                onFinish?.Invoke(result, null);
            }
        }
        
        protected override bool UnloadAsset()
        {
            if (IsAssetValid())
            {
                var cachedAsset = CachedAsset;
                if (cachedAsset is Object asset)
                {
                    TryUnloadAssetInternal(asset);
                }
                else if (cachedAsset is IList assetList)
                {
                    foreach (var item in assetList)
                    {
                        TryUnloadAssetInternal(item);
                    }
                }
            }
            return true;
        }

        protected void TryUnloadAssetInternal(object asset)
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
        public override bool IsAssetValid()
        {
            return base.IsAssetValid() && IsAssetValidUnity();
        }

        protected override void OnDispose()
        {
            if (!TryUnloadAsset())
            {
                //卸载失败，强制Unload
                Log.Error(LogTag, $"Failed to unload asset on Dispose, try force unload '{Key}'.");
                UnloadAsset();
            }
        }
    }
}
#endif