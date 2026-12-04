///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//#if UNITY_5_3_OR_NEWER
//using System.Threading.Tasks;
//using UnityEngine.ResourceManagement.AsyncOperations;
//using UnityEngine.AddressableAssets;
//using System.Collections.Generic;
//using System.Runtime.CompilerServices;
//
//namespace PBBox.Core.AssetManagement.Unity
//{
//    [AssetLoaderAssign(AssetLoadType.Addressable, -1)]
//    public class AddressableAssetLoader : AssetLoaderBase
//    {
//        private AsyncOperationHandle m_Handler;
//        protected override string LogTag => "AddressableLoader";
//        
//        public AddressableAssetLoader(string key) : base(key)
//        {
//        }
//
//        protected override TAsset LoadAsset<TAsset>()
//        {
//            if (!m_Handler.IsValid())
//            {
//                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key);
//            }
//            return m_Handler.WaitForCompletion() as TAsset;
//        }
//
//        protected override async Task<TAsset> LoadAssetAsync<TAsset>()
//        {
//            if (!m_Handler.IsValid())
//            {
//                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key);
//            }
//            var task = await m_Handler.Task as TAsset;
//            return task;
//        }
//
//        protected override IList<TAsset> LoadAssetList<TAsset>()
//        {
//            if (!m_Handler.IsValid())
//            {
//                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key, null);
//            }
//            return m_Handler.WaitForCompletion() as IList<TAsset>;
//        }
//
//        protected override async Task<IList<TAsset>> LoadAssetListAysnc<TAsset>(System.Action<TAsset> onLoadOne)
//        {
//            if (!m_Handler.IsValid())
//            {
//                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key, onLoadOne);
//            }
//            return await m_Handler.Task as IList<TAsset>;
//        }
//
//        protected override bool UnloadAsset()
//        {
//            if (m_Handler.IsValid())
//            {
//                Addressables.Release(m_Handler);
//                m_Handler = default;
//            }
//            return true;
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