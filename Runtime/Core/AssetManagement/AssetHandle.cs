///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//using System;
//using System.Collections.Generic;
//using System.Runtime.CompilerServices;
//using System.Threading.Tasks;
//
//namespace PBBox.Core.AssetManagement
//{
//    public abstract class AssetHandleBase<T> : IDisposable where T : class
//    {
//        [NonSerialized]
//        protected T _asset;
//#if UNITY_5_3_OR_NEWER
//        [UnityEngine.SerializeField, UnityEngine.Tooltip("资源加载器的键，一般是资源的路径。")]
//#endif
//        protected string _key;
//
//#if UNITY_5_3_OR_NEWER
//        [UnityEngine.SerializeField, UnityEngine.Tooltip("资源加载器的类型。")]
//#endif
//        protected AssetLoadType _loadType;
//
//        [NonSerialized]
//        private Task<T> _loadingTask;
//        [NonSerialized]
//        private bool _isDisposed;
//        [NonSerialized]
//        private int? _managerVersion;
//        /// <summary>
//        /// 资源Key
//        /// </summary>
//        public string Key => _key;
//        /// <summary>
//        /// 资源加载类型
//        /// </summary>
//        public AssetLoadType LoadType => _loadType;
//        public T Asset => _asset;
//
//        public AssetHandleBase(string key, AssetLoadType loaderTypeId = AssetLoadType.Default)
//        {
//            _key = key;
//            _loadType = loaderTypeId;
//            _asset = null;
//        }
//
//        public AssetHandleBase(string key, int loaderTypeId)
//        {
//            _key = key;
//            _loadType = (AssetLoadType)loaderTypeId;
//            _asset = null;
//        }
//
//        public AssetHandleBase(AssetKey assetKey)
//        {
//            _key = assetKey.Path;
//            _loadType = assetKey.LoadType;
//            _asset = null;
//        }
//
//        public bool IsVaild()
//        {
//            return !_isDisposed && !string.IsNullOrEmpty(_key);
//        }
//
//        /// <summary>
//        /// 加载资源，如果资源已加载，则返回已加载的资源。已加载时不会额外增加引用计数。
//        /// 异步加载进行中时，同步加载的行为由资源加载器决定。
//        /// </summary>
//        /// <returns></returns>
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public T GetOrLoad()
//        {
//            if (!IsVaild())
//            {
//                throw new InvalidOperationException(
//                    Log.DecoException("Cannot load an asset using an invalid or disposed handle.", "AssetHandle", Log.PBBoxLoggerName));
//            }
//            if (_asset == null)
//            {
//                string key = Key;
//                int loadType = (int)LoadType;
//                var manager = TryGetManager();
//                T asset = AcquireAsset(manager);
//                if (asset != null)
//                {
//                    if (_isDisposed || _asset != null)
//                    {
//                        ReleaseExtraReference(_managerVersion, key, loadType);
//                    }
//                    else
//                    {
//                        _asset = asset;
//                    }
//                }
//            }
//            return _asset;
//        }
//
//        /// <summary>
//        /// 加载资源，如果资源已加载，则返回已加载的资源。并发调用共享同一个加载任务。
//        /// 加载期间 Dispose 句柄时，加载完成后自动释放资源并返回 null。
//        /// </summary>
//        /// <param name="onFinish"></param>
//        /// <returns></returns>
//        public async Task<T> GetOrLoadAsync(Action<T> onFinish = null)
//        {
//            if (!IsVaild())
//            {
//                throw new InvalidOperationException(
//                    Log.DecoException("Cannot load an asset using an invalid or disposed handle.", "AssetHandle", Log.PBBoxLoggerName));
//            }
//            if (_asset == null)
//            {
//                if (_loadingTask == null)
//                {
//                    var manager = TryGetManager();
//                    _loadingTask = AcquireAssetAsync(manager);
//                }
//                var loadingTask = _loadingTask;
//                T asset;
//                try
//                {
//                    asset = await loadingTask;
//                }
//                catch
//                {
//                    if (_loadingTask == loadingTask)
//                    {
//                        _loadingTask = null;
//                        if (_isDisposed)
//                        {
//                            _key = null;
//                        }
//                    }
//                    throw;
//                }
//                if (_loadingTask == loadingTask)
//                {
//                    _loadingTask = null;
//                    if (_isDisposed)
//                    {
//                        if (asset != null)
//                        {
//                            ReleaseExtraReference(_managerVersion, Key, (int)LoadType);
//                        }
//                        _key = null;
//                    }
//                    else if (asset != null)
//                    {
//                        if (_asset != null)
//                        {
//                            ReleaseExtraReference(_managerVersion, Key, (int)LoadType);
//                        }
//                        else
//                        {
//                            _asset = asset;
//                        }
//                    }
//                }
//            }
//            onFinish?.Invoke(_asset);
//            return _asset;
//        }
//
//        protected abstract T AcquireAsset(IAssetManager assetManager);
//        protected abstract Task<T> AcquireAssetAsync(IAssetManager assetManager, Action<T> onFinish = null);
//
//        private IAssetManager TryGetManager()
//        {
//            if (_managerVersion.HasValue && _managerVersion.Value != IAssetManager.Version)
//            {
//                if (_asset != null || _loadingTask != null)
//                {
//                    throw new InvalidOperationException(
//                        Log.DecoException("Asset handle version mismatch.", "AssetHandle", Log.PBBoxLoggerName));
//                }
//            }
//            var manager = IAssetManager.Instance;
//            //更新version
//            _managerVersion = IAssetManager.Version;
//            return manager;
//        }
//
//
//        private static void ReleaseExtraReference(int? version, string key, int loadType)
//        {
//            if (!version.HasValue || version.Value != IAssetManager.Version)
//            {
//                return;
//            }
//            IAssetManager.InstanceRaw?.ReleaseAsset(key, loadType);
//        }
//
//        /// <summary>
//        /// 释放已加载的资源，减少引用计数。不会取消正在进行的异步加载。
//        /// </summary>
//        public void Release()
//        {
//            if (_asset == null)
//            {
//                Log.Warning($"Attempted to release asset for key '{Key}' but it is not loaded.", "AssetHandle", Log.PBBoxLoggerName);
//                return;
//            }
//            if (!_managerVersion.HasValue || _managerVersion.Value != IAssetManager.Version)
//            {
//                Log.Warning($"Attempted to release asset for key '{Key}' but the manager version is outdated.", "AssetHandle", Log.PBBoxLoggerName);
//            }
//            else
//            {
//                IAssetManager.InstanceRaw?.ReleaseAsset(Key, ref _asset, (int)LoadType);
//            }
//            _asset = null;
//        }
//
//        public void Dispose()
//        {
//            if (_isDisposed)
//            {
//                return;
//            }
//            _isDisposed = true;
//            if (_asset != null)
//            {
//                Release();
//            }
//            if (_loadingTask == null)
//            {
//                _key = null;
//            }
//            _managerVersion = null;
//        }
//    }
//
//    /// <summary>
//    /// 资源句柄，用于管理资源的加载和释放。
//    /// </summary>
//    /// <typeparam name="T">Asset的类型</typeparam>
//    [System.Serializable]
//    public class AssetHandle<T> : AssetHandleBase<T> where T : class
//    {
//        public AssetHandle(string key, AssetLoadType loaderTypeId = AssetLoadType.Default) : base(key, loaderTypeId) { }
//        public AssetHandle(string key, int loaderTypeId) : base(key, loaderTypeId) { }
//        public AssetHandle(AssetKey assetKey) : base(assetKey) { }
//
//        public AssetHandle(AssetHandle<T> other) : base(other._key, other._loadType) { }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        protected override T AcquireAsset(IAssetManager manager)
//        {
//            return manager.AcquireAsset<T>(Key, LoadType);
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        protected override Task<T> AcquireAssetAsync(IAssetManager manager, Action<T> onFinish = null)
//        {
//            return manager.AcquireAssetAsync<T>(Key, LoadType, onFinish);
//        }
//
//        public override string ToString()
//        {
//            return $"AssetHandle<{nameof(T)}>: Key='{Key}', LoadType='{LoadType}', Asset={(_asset != null ? _asset.ToString() : "null")}";
//        }
//    }
//
//    /// <summary>
//    /// 资源列表句柄，用于管理同一key下的多个资源的加载和释放。
//    /// </summary>
//    /// <typeparam name="T"></typeparam>
//    public class AssetListHandle<T> : AssetHandleBase<IList<T>> where T : class
//    {
//        public AssetListHandle(string key, AssetLoadType loaderTypeId = AssetLoadType.Default) : base(key, loaderTypeId) { }
//        public AssetListHandle(string key, int loaderTypeId) : base(key, loaderTypeId) { }
//        public AssetListHandle(AssetKey assetKey) : base(assetKey) { }
//
//        public AssetListHandle(AssetListHandle<T> other) : base(other._key, other._loadType) { }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        protected override IList<T> AcquireAsset(IAssetManager manager)
//        {
//            return manager.AcquireAssetList<T>(Key, LoadType);
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        protected override Task<IList<T>> AcquireAssetAsync(IAssetManager manager, Action<IList<T>> onFinish = null)
//        {
//            return manager.AcquireAssetListAsync<T>(Key, LoadType, onFinish);
//        }
//
//        public override string ToString()
//        {
//            return $"AssetHandles<{nameof(T)}>: Key='{Key}', LoadType='{LoadType}', Asset={(_asset != null ? string.Join(", ", _asset) : "null")}";
//        }
//    }
//}