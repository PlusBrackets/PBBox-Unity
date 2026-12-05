/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Threading.Tasks;

namespace PBBox.Core.AssetManagement
{
    [Serializable]
    public class AssetRef<T> : IDisposable where T : class
    {
#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField, UnityEngine.Tooltip("资源加载器的键，一般是资源的路径。")]
#endif
        protected AssetKey _key;

        [NonSerialized]
        private AssetHandle<T> _handle;
        [NonSerialized]
        private bool _isDisposed;

        public AssetKey Key => _key;
        public T Asset => _handle.Asset;
        /// <summary>
        /// 是否有效，未被释放、资源已加载或正在加载中、且未过期
        /// </summary>
        public bool IsValid => !_isDisposed && _handle.IsValid;
        /// <summary>
        /// 是否有效且存在资源实例
        /// </summary>
        public bool IsAssetValid => !_isDisposed && _handle.IsAssetValid;
        public Exception Exception => _handle.Exception;

        public AssetRef(AssetKey key)
        {
            _key = key;
        }

        public AssetRef(string path, int loadType) : this(new AssetKey(path, loadType))
        {
        }

        public AssetRef(string path, AssetLoadType loadType = AssetLoadType.Default) : this(new AssetKey(path, loadType))
        {
        }

        public T GetOrLoad()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(AssetRef<T>));
            }
            if (!_handle.IsAssetValid || _handle.IsLoading)
            {
                var handle = IAssetManager.Instance.AcquireAsset<T>(_key);
                if (handle.IsValid)
                {
                    _handle.Dispose();
                    _handle = handle;
                }
                if(_isDisposed)
                {
                    _handle.Dispose();
                }
            }
            return _handle.IsValid ? _handle.Asset : null;
        }

        public Task<T> GetOrLoadAsync(Action<T> onFinish = null)
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(AssetRef<T>));
            }
            if (!_handle.IsAssetValid)
            {
                var handle = IAssetManager.Instance.AcquireAssetAsync<T>(_key);
                _handle.Dispose();
                _handle = handle;
                if (_isDisposed)
                {
                    _handle.Dispose();
                }
            }
            if (onFinish != null)
            {
                if (_handle.IsValid && _handle.IsLoading)
                {
                    _handle.OnLoadCompleted += handle => onFinish.Invoke(handle.IsAssetValid ? handle.Asset : null);
                }
                else
                {
                    onFinish.Invoke(_handle.IsValid ? _handle.Asset : null);
                }
            }
            return _handle.IsValid ? _handle.Task : Task.FromResult<T>(null);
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