/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Threading.Tasks;

namespace PBBox.Core.AssetManagement
{
    public class AssetRef<T> : IDisposable where T : class
    {
#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField, UnityEngine.Tooltip("资源加载器的键，一般是资源的路径。")]
#endif
        protected string _key;

#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField, UnityEngine.Tooltip("资源加载器的类型。")]
#endif
        protected AssetLoadType _loadType;

        // Implementation goes here
        private AssetHandle2<T> _handle;
        private bool _isDisposed;
        public T Asset => _handle.Asset;
        public bool IsValid => !_isDisposed && _handle.IsValid;

        public AssetRef(string key, AssetLoadType loadType)
        {
            _key = key;
            _loadType = loadType;
        }

        public AssetRef(string key, int loadType) : this(key, (AssetLoadType)loadType)
        {
        }

        public AssetRef(AssetKey assetKey) : this(assetKey.Key, assetKey.LoadType)
        {
        }

        public T GetOrLoad()
        {
            if (!_handle.IsValid || _handle.IsLoading)
            {
                var handle = IAssetManager.Instance.AcquireAsset<T>(_key, (int)_loadType);
                _handle.Dispose();
                _handle = handle;
            }
            return _handle.Asset;
        }

        public Task<T> GetOrLoadAsync(Action<T> onFinish = null)
        {
            if (!_handle.IsValid)
            {
                _handle = IAssetManager.Instance.AcquireAssetAsync<T>(_key, (int)_loadType, onFinish);
            }
            return _handle.Task;
        }

        public void Release()
        {
            _handle.Release();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }
            _isDisposed = true;
            _handle.Dispose();
            _handle = default;
        }
    }
}