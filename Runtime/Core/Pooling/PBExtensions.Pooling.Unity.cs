/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER

using System;
using System.Threading.Tasks;
using PBBox.Core.AssetManagement;
using PBBox.Core.Pooling;
using PBBox.Core.Pooling.Unity;
using UnityEngine;

namespace PBBox
{
    public static partial class PBExtensions
    {
        #region GameObject Pool Get or Create
        public static IObjectPool<T> GetOrCreatePool<T>(this IPoolManager manager, object key, T template, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component

        public static IObjectPool<T> GetOrCreateGameObjectPool<T>(this IPoolManager manager, string key, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = manager.GetOrCreatePool<T>(key);
            if (pool == null)
            {
                pool = createFunc != null ? createFunc.Invoke(prefab) : ObjectPool.CreateGameObjectFactoryInternal<T>(prefab);
                if (!manager.RegisterPool(key, pool))
                {
                    pool.Dispose();
                    throw new System.Exception("Failed to register pool for key: " + key);
                }
            }
            return pool;
        }

        public static IObjectPool<T> GetOrCreateGameObjectPool<T>(this IPoolManager manager, int key, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = manager.GetOrCreatePool<T>(key);
            if (pool == null)
            {
                pool = createFunc != null ? createFunc.Invoke(prefab) : ObjectPool.CreateGameObjectFactoryInternal<T>(prefab);
                if (!manager.RegisterPool(key, pool))
                {
                    pool.Dispose();
                    throw new System.Exception("Failed to register pool for key: " + key);
                }
            }
            return pool;
        }

        public static IObjectPool<T> GetOrCreateGameObjectPool<T>(this IPoolManager manager, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = manager.GetOrCreatePool<T>(prefab);
            if (pool == null)
            {
                pool = createFunc != null ? createFunc.Invoke(prefab) : ObjectPool.CreateGameObjectFactoryInternal<T>(prefab);
                if (!manager.RegisterPool(prefab, pool))
                {
                    pool.Dispose();
                    throw new System.Exception("Failed to register pool for prefab: " + prefab.name);
                }
            }
            return pool;
        }


        public static IObjectPool<T> GetOrCreateGameObjectPool<T>(this IPoolManager manager, string key, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = manager.GetOrCreatePool<T>(key);
            if (pool == null)
            {
                pool = createFunc != null ? createFunc.Invoke(assetKey) : ObjectPool.CreateGameObjectFactoryInternal<T>(assetKey);
                if (!manager.RegisterPool(key, pool))
                {
                    pool.Dispose();
                    throw new System.Exception("Failed to register pool for key: " + key);
                }
            }
            return pool;
        }

        public static IObjectPool<T> GetOrCreateGameObjectPool<T>(this IPoolManager manager, int key, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = manager.GetOrCreatePool<T>(key);
            if (pool == null)
            {
                pool = createFunc != null ? createFunc.Invoke(assetKey) : ObjectPool.CreateGameObjectFactoryInternal<T>(assetKey);
                if (!manager.RegisterPool(key, pool))
                {
                    pool.Dispose();
                    throw new System.Exception("Failed to register pool for key: " + key);
                }
            }
            return pool;
        }

        public static IObjectPool<T> GetOrCreateGameObjectPool<T>(this IPoolManager manager, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            return GetOrCreateGameObjectPool(manager, assetKey.Path, assetKey, createFunc);
        }
        #endregion

        public static T RentGameObject<T>(this IPoolManager manager, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            return GetOrCreateGameObjectPool(manager, prefab, createFunc)?.Rent();
        }

        public static T RentGameObject<T>(this IPoolManager manager, string key, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            return GetOrCreateGameObjectPool(manager, key, assetKey, createFunc)?.Rent();
        }

        public static T RentGameObject<T>(this IPoolManager manager, int key, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            return GetOrCreateGameObjectPool(manager, key, assetKey, createFunc)?.Rent();
        }

        public static T RentGameObject<T>(this IPoolManager manager, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            return GetOrCreateGameObjectPool(manager, assetKey, createFunc)?.Rent();
        }
        
    }
}
#endif