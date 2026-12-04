/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace PBBox.Core.AssetManagement
{
    internal sealed partial class PbAssetManager : IAssetLoaderManager
    {
        /// <summary>
        /// 加载器容器列表
        /// ?种类不多，直接用List存储
        /// </summary>
        private List<Container> _loaderContainers = new List<Container>();


        public Func<AssetKey, IAssetLoader> GetLoaderFactory(int loadTypeId)
        {
            var container = GetContainer(loadTypeId);
            return container?.LoaderFactory;
        }

        public void RegisterLoaderFactory(int loadTypeId, Func<AssetKey, IAssetLoader> loaderFactory)
        {
            var container = GetContainer(loadTypeId);
            if (container == null)
            {
                container = new Container(this)
                {
                    LoaderTypeId = loadTypeId
                };
                _loaderContainers.Add(container);
            }
            container.LoaderFactory = loaderFactory;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Container GetContainer(int loadTypeId)
        {
            loadTypeId = GetRealLoadTypeId(loadTypeId);
            return _loaderContainers.Find(c => c.LoaderTypeId == loadTypeId);
        }
        
        /// <summary>
        /// 获取实际的加载器类型ID，如果传入的是默认类型ID，则返回设置好的默认加载类型Id
        /// </summary>
        /// <param name="loadTypeId"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int GetRealLoadTypeId(int loadTypeId)
        {
            switch (loadTypeId)
            {
                case (int)AssetLoadType.Default:
                    return PBBoxSettings.AssetLoaderDefaultId;
                default:
                    return loadTypeId;
            }
        }

        private IAssetLoader GetLoader(AssetKey key)
        {
            var container = GetContainer(key.LoadTypeId);
            if (container == null)
            {
                Log.Error($"Loader container for type ID {key.LoadTypeId} not found. Please register a loader factory for this type ID first.", nameof(IAssetManager), Log.PBBoxLoggerName);
                return null;
            }
            return container.GetOrCreateLoader(key.Path);
        }

        private void OnLoaderRefCountToZero(IAssetLoader loader, IAssetOperate operate)
        {
            TryUnloadAssetWithStrategy(loader);
        }

        private class Container:IDisposable
        {
            private PbAssetManager _manager;

            public int LoaderTypeId { get; set; }
            public Dictionary<string, IAssetLoader> Loaders { get; } = new Dictionary<string, IAssetLoader>();
            public Func<AssetKey, IAssetLoader> LoaderFactory { get; set; } = null;

            public Container(PbAssetManager manager)
            {
                _manager = manager;
            }

            public void Dispose()
            {
                foreach (var loader in Loaders.Values)
                {
                    loader.Dispose();
                }
                Loaders.Clear();
                LoaderFactory = null;
            }

            public IAssetLoader GetOrCreateLoader(string path)
            {
                if (!Loaders.TryGetValue(path, out var loader))
                {
                    if (LoaderFactory != null)
                    {
                        loader = LoaderFactory(new AssetKey(path, LoaderTypeId));
                        loader.OnReferenceCountToZero += _manager.OnLoaderRefCountToZero;
                        if (loader != null)
                        {
                            Loaders[path] = loader;
                        }
                        else
                        {
                            Log.Error($"Loader factory failed to create loader for key '{path}' and type ID {LoaderTypeId}.", nameof(IAssetManager), Log.PBBoxLoggerName);
                        }
                    }
                    else
                    {
                        Log.Error($"Loader factory for type ID {LoaderTypeId} is not registered.", nameof(IAssetManager), Log.PBBoxLoggerName);
                    }
                }
                return loader;
            }
        }
    }
}