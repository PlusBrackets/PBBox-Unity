/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.AssetManagement;
using PBBox.Core.Pooling;
using PBBox.Core.Pooling.Unity;
using UnityEngine;

namespace PBBox
{
    public static partial class PBExtensions
    {
        public static T RentGameObject<T>(this IPoolHub<object> hub, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            return hub.GetOrCreatePool(prefab, prefab, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>)?.Rent();
        }

        public static PooledObject RentGameObject<T>(this IPoolHub<object> hub, GameObject prefab, out T obj, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = hub.GetOrCreatePool(prefab, prefab, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<T> RentGameObjectAsync<T>(this IPoolHub<object> hub, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null, CancellationToken cancellationToken = default) where T : Component
        {
            var pool = hub.GetOrCreatePool(prefab, prefab, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool is IAsyncObjectPool<T> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }


        public static T RentGameObject<T, TKey>(this IPoolHub<TKey> hub, TKey key, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            return hub.GetOrCreatePool(key, prefab, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>)?.Rent();
        }

        public static PooledObject RentGameObject<T, TKey>(this IPoolHub<TKey> hub, TKey key, GameObject prefab, out T obj, Func<GameObject, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = hub.GetOrCreatePool(key, prefab, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<T> RentGameObjectAsync<T, TKey>(this IPoolHub<TKey> hub, TKey key, GameObject prefab, Func<GameObject, IObjectPool<T>> createFunc = null, CancellationToken cancellationToken = default) where T : Component
        {
            var pool = hub.GetOrCreatePool(key, prefab, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool is IAsyncObjectPool<T> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }


        public static T RentGameObject<T>(this IPoolHub<object> hub, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            return hub.GetOrCreatePool(assetKey.Path, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>)?.Rent();
        }

        public static PooledObject RentGameObject<T>(this IPoolHub<object> hub, AssetKey assetKey, out T obj, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = hub.GetOrCreatePool(assetKey.Path, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<T> RentGameObjectAsync<T, TKey>(this IPoolHub<object> hub, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null, CancellationToken cancellationToken = default) where T : Component
        {
            var pool = hub.GetOrCreatePool(assetKey.Path, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool is IAsyncObjectPool<T> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }


        public static T RentGameObject<T>(this IPoolHub<string> hub, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            return hub.GetOrCreatePool(assetKey.Path, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>)?.Rent();
        }

        public static PooledObject RentGameObject<T>(this IPoolHub<string> hub, AssetKey assetKey, out T obj, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = hub.GetOrCreatePool(assetKey.Path, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<T> RentGameObjectAsync<T>(this IPoolHub<string> hub, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null, CancellationToken cancellationToken = default) where T : Component
        {
            var pool = hub.GetOrCreatePool(assetKey.Path, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool is IAsyncObjectPool<T> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }


        public static T RentGameObject<T, TKey>(this IPoolHub<TKey> hub, TKey key, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            return hub.GetOrCreatePool(key, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>)?.Rent();
        }

        public static PooledObject RentGameObject<T, TKey>(this IPoolHub<TKey> hub, TKey key, AssetKey assetKey, out T obj, Func<AssetKey, IObjectPool<T>> createFunc = null) where T : Component
        {
            var pool = hub.GetOrCreatePool(key, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<T> RentGameObjectAsync<T, TKey>(this IPoolHub<TKey> hub, TKey key, AssetKey assetKey, Func<AssetKey, IObjectPool<T>> createFunc = null, CancellationToken cancellationToken = default) where T : Component
        {
            var pool = hub.GetOrCreatePool(key, assetKey, createFunc ?? ObjectPool.CreateGameObjectFactoryInternal<T>);
            if (pool is IAsyncObjectPool<T> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }

    }
}
#endif