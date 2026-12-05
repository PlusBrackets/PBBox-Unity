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
    public class AddressableAssetLoader : AssetLoaderBase
    {
        private AsyncOperationHandle m_Handler;
        protected override string LogTag => "AddressableLoader";
        
        public AddressableAssetLoader(AssetKey key) : base(key)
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

        protected override void LoadAssetAsync<TAsset>(Action<TAsset, Exception> onFinish)
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key.Path);
            }
            Action<AsyncOperationHandle> callback = handle =>
            {
                if (handle.Status != AsyncOperationStatus.Succeeded)
                {
                    onFinish?.Invoke(default, new Exception("Failed to load asset."));
                }
                else
                {
                    if (handle.Result is TAsset asset)
                    {
                        onFinish?.Invoke(asset, null);
                    }
                    else
                    {
                        onFinish?.Invoke(default, new Exception("Failed to cast asset to the expected type."));
                        handle.Release();
                    }
                }
            };
            if (m_Handler.IsDone)
            {
                callback(m_Handler);
                return;
            }
            m_Handler.Completed += callback;
        }

        protected override void LoadAssetListAsync<TAsset>(Action<IList<TAsset>, Exception> onFinish, Action<TAsset> onLoadOne)
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key.Path, onLoadOne);
            }
            Action<AsyncOperationHandle> callback = handle =>
            {
                if (handle.Status != AsyncOperationStatus.Succeeded)
                {
                    onFinish?.Invoke(default, new Exception("Failed to load asset."));
                }
                else
                {
                    if (handle.Result is IList<TAsset> asset)
                    {
                        onFinish?.Invoke(asset, null);
                    }
                    else
                    {
                        onFinish?.Invoke(default, new Exception("Failed to cast asset to the expected type."));
                        handle.Release();
                    }
                }
            };
            if (m_Handler.IsDone)
            {
                callback(m_Handler);
                return;
            }
            m_Handler.Completed += callback;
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