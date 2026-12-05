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
                TryReleaseHandle(m_Handler);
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
            return GetSyncResult<TAsset>(m_Handler);
        }


        protected override IList<TAsset> LoadAssetList<TAsset>()
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key.Path, null);
            }
            return GetSyncResult<IList<TAsset>>(m_Handler);
        }

        private TResult GetSyncResult<TResult>(AsyncOperationHandle handle) where TResult : class
        {
            if (!handle.IsValid())
            {
                return null;
            }
            TResult result;
            try
            {
                result = (handle.IsDone ? handle.Result : handle.WaitForCompletion()) as TResult;
            }
            catch
            {
                if (handle.IsValid() && handle.IsDone && handle.Status == AsyncOperationStatus.Failed)
                {
                    TryReleaseHandle(handle);
                }
                throw;
            }
            if (!handle.IsValid() || (handle.IsDone && (handle.Status != AsyncOperationStatus.Succeeded || result == null)))
            {
                TryReleaseHandle(handle);
                return null;
            }
            return result;
        }
        
        protected override void LoadAssetAsync<TAsset>(Action<TAsset, Exception> onFinish)
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetAsync<TAsset>(Key.Path);
            }
            if (m_Handler.IsDone)
            {
                GetAsyncResult<TAsset>(m_Handler, onFinish);
                return;
            }
            m_Handler.Completed += handle => GetAsyncResult<TAsset>(handle, onFinish);
        }


        protected override void LoadAssetListAsync<TAsset>(Action<IList<TAsset>, Exception> onFinish, Action<TAsset> onLoadOne)
        {
            if (IsHandleNotValidAndFailedReset())
            {
                m_Handler = Addressables.LoadAssetsAsync<TAsset>(Key.Path, onLoadOne);
            }
            if (m_Handler.IsDone)
            {
                GetAsyncResult<IList<TAsset>>(m_Handler, onFinish);
                return;
            }
            m_Handler.Completed += handle => GetAsyncResult<IList<TAsset>>(handle, onFinish);
        }

        private void GetAsyncResult<T>(AsyncOperationHandle handle, Action<T, Exception> onFinish) where T : class
        {
            Exception ex = null;
            if (IsDisposed)
            {
                ex = new Exception("Addressable loader disposed.");
            }
            else if (!handle.IsValid() || handle.Status != AsyncOperationStatus.Succeeded)
            {
                ex = new Exception("Failed to load asset.");
            }
            var result = handle.IsValid() ? handle.Result as T : null;
            if (result == null && ex == null)
            {
                ex = new Exception("Failed to load asset.");
            }
            if (ex != null)
            {
                TryReleaseHandle(handle);
            }
            onFinish?.Invoke(result, ex);
        }
        
        private void TryReleaseHandle(AsyncOperationHandle handle)
        {
            if (m_Handler.IsValid() && m_Handler.Equals(handle))
            {
                m_Handler = default;
                handle.Release();
            }
        }

        protected override bool UnloadAsset()
        {
            TryReleaseHandle(m_Handler);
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