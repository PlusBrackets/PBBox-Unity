/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.AddressableAssets;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System;

namespace PBBox.Core.AssetManagement.Unity
{
    [AssetLoaderAssign(AssetLoadType.Addressable, -1)]
    public class AddressableAssetLoaderNew : AssetLoaderNew
    {
        private AsyncOperationHandle m_Handler;
        protected override string LogTag => "AddressableLoader";
        
        public AddressableAssetLoaderNew(string key) : base(key)
        {
        }

        protected override AssetOperate<T> CreateOperate<T>()
        {
            return new AssetOperate<T>();
        }

        protected override TAsset LoadAsset<TAsset>()
        {
            if (!m_Handler.IsValid())
            {
                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key);
            }
            if (m_Handler.IsDone)
            {
                return m_Handler.Result as TAsset;
            }
            return m_Handler.WaitForCompletion() as TAsset;
        }


        protected override IList<TAsset> LoadAssetList<TAsset>()
        {
            if (!m_Handler.IsValid())
            {
                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key, null);
            }
            if (m_Handler.IsDone)
            {
                return m_Handler.Result as IList<TAsset>;
            }
            return m_Handler.WaitForCompletion() as IList<TAsset>;
        }

        protected override void LoadAssetAsync<TAsset>(Action<TAsset> onFinish)
        {
            if (!m_Handler.IsValid())
            {
                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key);
            }
            if (m_Handler.IsDone)
            {
                onFinish?.Invoke(m_Handler.Result as TAsset);
                return;
            }
            m_Handler.Completed += handle =>
            {
                onFinish?.Invoke(handle.Result as TAsset);
            };
        }

        protected override void LoadAssetListAsync<TAsset>(Action<IList<TAsset>> onFinish, Action<TAsset> onLoadOne)
        {
            if (!m_Handler.IsValid())
            {
                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key, onLoadOne);
            }
            if (m_Handler.IsDone)
            {
                onFinish?.Invoke(m_Handler.Result as IList<TAsset>);
                return;
            }
            m_Handler.Completed += handle =>
            {
                onFinish?.Invoke(handle.Result as IList<TAsset>);
            };
        }

        protected override bool UnloadAsset()
        {
            if (m_Handler.IsValid())
            {
                Addressables.Release(m_Handler);
                m_Handler = default;
            }
            return true;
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