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
        
        public AddressableAssetLoaderNew(AssetKey key) : base(key)
        {
        }

        protected override AssetOperate<T> CreateOperate<T>()
        {
            return new AssetOperate<T>(Key);
        }

        private bool IsHandleNotValidAndFailedReset()
        {
            if (!m_Handler.IsValid())
            {
                return true;
            }
            if (m_Handler.Status == AsyncOperationStatus.Failed)
            {
                m_Handler.Release();
                return true;
            }
            return false;
        }

        protected override TAsset LoadAsset<TAsset>()
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key.Path);
            }
            if (m_Handler.IsDone)
            {
                return m_Handler.Result as TAsset;
            }
            return m_Handler.WaitForCompletion() as TAsset;
        }


        protected override IList<TAsset> LoadAssetList<TAsset>()
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key.Path, null);
            }
            if (m_Handler.IsDone)
            {
                return m_Handler.Result as IList<TAsset>;
            }
            return m_Handler.WaitForCompletion() as IList<TAsset>;
        }

        protected override void LoadAssetAsync<TAsset>(Action<TAsset> onFinish)
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key.Path);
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
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key.Path, onLoadOne);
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