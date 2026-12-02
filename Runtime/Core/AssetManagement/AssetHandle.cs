/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;

namespace PBBox.Core.AssetManagement
{
    public abstract class AssetHandleBase<T> : IDisposable where T : class
    {
        [NonSerialized]
        protected T _asset;
#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField, UnityEngine.Tooltip("资源加载器的键，一般是资源的路径。")]
#endif
        protected string _key;

#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField, UnityEngine.Tooltip("资源加载器的类型。")]
#endif
        protected AssetLoadType _loadType;

        private int _refCount = 0;
        /// <summary>
        /// 资源Key
        /// </summary>
        public string Key => _key;
        /// <summary>
        /// 资源加载类型
        /// </summary>
        public AssetLoadType LoadType => _loadType;
        public T Asset => _asset;

        public AssetHandleBase(string key, AssetLoadType loaderTypeId = AssetLoadType.Default)
        {
            _key = key;
            _loadType = loaderTypeId;
            _asset = null;
        }

        public AssetHandleBase(string key, int loaderTypeId)
        {
            _key = key;
            _loadType = (AssetLoadType)loaderTypeId;
            _asset = null;
        }

        public AssetHandleBase(AssetKey assetKey)
        {
            _key = assetKey.Key;
            _loadType = assetKey.LoadType;
            _asset = null;
        }

        public bool IsVaild()
        {
            return !string.IsNullOrEmpty(_key);
        }

        /// <summary>
        /// 加载资源，如果资源已加载，则返回已加载的资源。已加载时不会额外增加引用计数。
        /// </summary>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T GetOrLoad()
        {
            if (_refCount == 0)
            {
                T asset = GetOrLoadInternal();
                _refCount++;
                _asset = asset;
                if (!IsVaild())
                {
                    Release();
                }
                TryNormalizeRefCount();
            }
            return _asset;
        }

        /// <summary>
        /// 加载资源，如果资源已加载，则返回已加载的资源。已加载时不会额外增加引用计数。
        /// </summary>
        /// <param name="onFinish"></param>
        /// <returns></returns>
        public async Task<T> GetOrLoadAsync(Action<T> onFinish = null)
        {
            if (_refCount == 0)
            {
                T asset = await GetOrLoadAsyncInternal();
                _refCount++;
                _asset = asset;
                if (!IsVaild())
                {
                    Release();
                }
                TryNormalizeRefCount();
            }
            onFinish?.Invoke(_asset);
            return _asset;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void TryNormalizeRefCount()
        {
            while (_refCount > 1)
            {
                _refCount--;
                IAssetManager.InstanceRaw?.ReleaseAsset(Key, ref _asset, (int)LoadType);
            }
        }

        protected abstract T GetOrLoadInternal();
        protected abstract Task<T> GetOrLoadAsyncInternal(Action<T> onFinish = null);

        /// <summary>
        /// 释放资源，减少引用计数
        /// </summary>
        public void Release()
        {
            if (_refCount <= 0)
            {
                Log.Warning($"Attempted to release asset for key '{Key}' but it is not loaded.", nameof(AssetHandleBase<T>), Log.PBBoxLoggerName);
                return;
            }
            _refCount--;
            IAssetManager.InstanceRaw?.ReleaseAsset(Key, ref _asset, (int)LoadType);
            _asset = null;
        }

        public void Dispose()
        {
            Release();
            _key = null;
        }
    }

    /// <summary>
    /// 资源句柄，用于管理资源的加载和释放。
    /// </summary>
    /// <typeparam name="T">Asset的类型</typeparam>
    [System.Serializable]
    public class AssetHandle<T> : AssetHandleBase<T> where T : class
    {
        public AssetHandle(string key, AssetLoadType loaderTypeId = AssetLoadType.Default) : base(key, loaderTypeId) { }
        public AssetHandle(string key, int loaderTypeId) : base(key, loaderTypeId) { }
        public AssetHandle(AssetKey assetKey) : base(assetKey) { }

        public AssetHandle(AssetHandle<T> other) : base(other._key, other._loadType) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected override T GetOrLoadInternal()
        {
            return IAssetManager.Instance.AcquireAsset<T>(Key, LoadType);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected override Task<T> GetOrLoadAsyncInternal(Action<T> onFinish = null)
        {
            return IAssetManager.Instance.AcquireAssetAsync<T>(Key, LoadType, onFinish);
        }

        public override string ToString()
        {
            return $"AssetHandle<{nameof(T)}>: Key='{Key}', LoadType='{LoadType}', Asset={(_asset != null ? _asset.ToString() : "null")}";
        }
    }

    /// <summary>
    /// 资源列表句柄，用于管理同一key下的多个资源的加载和释放。
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class AssetListHandle<T> : AssetHandleBase<IList<T>> where T : class
    {
        public AssetListHandle(string key, AssetLoadType loaderTypeId = AssetLoadType.Default) : base(key, loaderTypeId) { }
        public AssetListHandle(string key, int loaderTypeId) : base(key, loaderTypeId) { }
        public AssetListHandle(AssetKey assetKey) : base(assetKey) { }

        public AssetListHandle(AssetListHandle<T> other) : base(other._key, other._loadType) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected override IList<T> GetOrLoadInternal()
        {
            return IAssetManager.Instance.AcquireAssetList<T>(Key, LoadType);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected override Task<IList<T>> GetOrLoadAsyncInternal(Action<IList<T>> onFinish = null)
        {
            return IAssetManager.Instance.AcquireAssetListAsync<T>(Key, LoadType, onFinish);
        }

        public override string ToString()
        {
            return $"AssetHandles<{nameof(T)}>: Key='{Key}', LoadType='{LoadType}', Asset={(_asset != null ? string.Join(", ", _asset) : "null")}";
        }
    }
}