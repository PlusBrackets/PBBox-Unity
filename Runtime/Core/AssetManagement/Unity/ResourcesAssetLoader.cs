///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//#if UNITY_5_3_OR_NEWER
//using System.Collections.Generic;
//using System.Collections;
//using System.Threading.Tasks;
//using UnityEngine;
//using System.Runtime.CompilerServices;
//
//namespace PBBox.Core.AssetManagement.Unity
//{
//    [AssetLoaderAssign(AssetLoadType.Resources, -1)]
//    public class ResourcesAssetLoader : AssetLoaderBase
//    {
//        protected override string LogTag => "ResourcesLoader";
//
//        public ResourcesAssetLoader(string key) : base(key)
//        {
//        }
//
//        protected override TAsset LoadAsset<TAsset>()
//        {
//            return Resources.Load(Key, typeof(TAsset)) as TAsset;
//        }
//
//        protected override async Task<TAsset> LoadAssetAsync<TAsset>()
//        {
//            var tcs = new TaskCompletionSource<TAsset>();
//            Resources.LoadAsync(Key, typeof(TAsset)).completed += (op) =>
//            {
//                if (op is ResourceRequest request)
//                {
//                    tcs.SetResult(request.asset as TAsset);
//                }
//                else
//                {
//                    tcs.SetException(new System.Exception("Failed to load asset asynchronously."));
//                }
//            };
//            return await tcs.Task;
//        }
//
//        protected override IList<TAsset> LoadAssetList<TAsset>()
//        {
//            var array = Resources.LoadAll(Key, typeof(TAsset));
//            return ConvertToList<TAsset>(array);
//        }
//
//        protected override Task<IList<TAsset>> LoadAssetListAysnc<TAsset>(System.Action<TAsset> onLoadOne)
//        {
//            // Unity's Resources API does not support async loading for multiple assets.
//            var result = LoadAssetList<TAsset>();
//            if (onLoadOne != null)
//            {
//                foreach (var asset in result)
//                {
//                    onLoadOne.Invoke(asset);
//                }
//            }
//            return Task.FromResult(result);
//        }
//
//        protected override bool UnloadAsset()
//        {
//            if (IsAssetVaild())
//            {
//                if (_asset is Object asset)
//                {
//                    TryUnloadAsset(asset);
//                }
//                else if (_asset is IList assetList)
//                {
//                    foreach (var item in assetList)
//                    {
//                        TryUnloadAsset(item);
//                    }
//                }
//            }
//            return true;
//        }
//
//        protected void TryUnloadAsset(object asset)
//        {
//            if (asset is GameObject || asset is Component)
//            {
//                return;
//            }
//            else if (asset is Object unityObject)
//            {
//                Resources.UnloadAsset(unityObject);
//            }
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public override bool IsAssetVaild()
//        {
//            return base.IsAssetVaild() && IsAssetVaildUnity();
//        }
//
//        protected override void OnDispose()
//        {
//            if (!TryUnloadAsset())
//            {
//                //TODO 卸载失败，等待或强制Unload
//            }
//        }
//    }
//}
//#endif