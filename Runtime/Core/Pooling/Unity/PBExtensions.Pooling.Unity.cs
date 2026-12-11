/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.AssetManagement;
using PBBox.Core.Pooling;
using PBBox.Core.Pooling.Unity;
using UnityEngine;

namespace PBBox
{
    using PooledGO = PooledGameObject;
    using GOPoolDef = GameObjectPoolDefinition;

    public static partial class PBExtensions
    {
        public static PooledGO RentGameObject<TKey>(this IPoolHub<TKey> hub, TKey key, GameObject prefab, Func<GameObject, IObjectPool<PooledGO>> createFunc = null)
        {
            return hub.GetOrCreatePool(key, prefab, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal)?.Rent();
        }

        public static PooledHandle<PooledGO> RentGameObject<TKey>(this IPoolHub<TKey> hub, TKey key, GameObject prefab, out PooledGO obj, Func<GameObject, IObjectPool<PooledGO>> createFunc = null)
        {
            var pool = hub.GetOrCreatePool(key, prefab, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<PooledGO>(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<PooledGO> RentGameObjectAsync<TKey>(this IPoolHub<TKey> hub, TKey key, GameObject prefab, Func<GameObject, IObjectPool<PooledGO>> createFunc = null, CancellationToken cancellationToken = default)
        {
            var pool = hub.GetOrCreatePool(key, prefab, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal);
            if (pool is IAsyncObjectPool<PooledGO> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }

        /// <summary>
        /// 使用prefab作为key
        /// </summary>
        public static PooledGO RentGameObject(this IPoolHub<GameObject> hub, GameObject prefab, Func<GameObject, IObjectPool<PooledGO>> createFunc = null)
            => RentGameObject(hub, prefab, prefab, createFunc);

        /// <summary>
        /// 使用prefab作为key
        /// </summary>
        public static PooledHandle<PooledGO> RentGameObject(this IPoolHub<GameObject> hub, GameObject prefab, out PooledGO obj, Func<GameObject, IObjectPool<PooledGO>> createFunc = null)
            => RentGameObject(hub, prefab, prefab, out obj, createFunc);

        /// <summary>
        /// 使用prefab作为key
        /// </summary>
        public static Task<PooledGO> RentGameObjectAsync(this IPoolHub<GameObject> hub, GameObject prefab, Func<GameObject, IObjectPool<PooledGO>> createFunc = null, CancellationToken cancellationToken = default)
            => RentGameObjectAsync(hub, prefab, prefab, createFunc, cancellationToken);


        public static PooledGO RentGameObject<TKey>(this IPoolHub<TKey> hub, TKey key, AssetKey assetKey, Func<AssetKey, IObjectPool<PooledGO>> createFunc = null)
        {
            return hub.GetOrCreatePool(key, assetKey, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal)?.Rent();
        }

        public static PooledHandle<PooledGO> RentGameObject<TKey>(this IPoolHub<TKey> hub, TKey key, AssetKey assetKey, out PooledGO obj, Func<AssetKey, IObjectPool<PooledGO>> createFunc = null)
        {
            var pool = hub.GetOrCreatePool(key, assetKey, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<PooledGO>(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<PooledGO> RentGameObjectAsync<TKey>(this IPoolHub<TKey> hub, TKey key, AssetKey assetKey, Func<AssetKey, IObjectPool<PooledGO>> createFunc = null, CancellationToken cancellationToken = default)
        {
            var pool = hub.GetOrCreatePool(key, assetKey, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal);
            if (pool is IAsyncObjectPool<PooledGO> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }

        /// <summary>
        /// 使用assetKey.Path作为key
        /// </summary>
        public static PooledGO RentGameObject(this IPoolHub<string> hub, AssetKey assetKey, Func<AssetKey, IObjectPool<PooledGO>> createFunc = null)
            => RentGameObject(hub, assetKey.Path, assetKey, createFunc);

        /// <summary>
        /// 使用assetKey.Path作为key
        /// </summary>
        public static PooledHandle<PooledGO> RentGameObject(this IPoolHub<string> hub, AssetKey assetKey, out PooledGO obj, Func<AssetKey, IObjectPool<PooledGO>> createFunc = null)
            => RentGameObject(hub, assetKey.Path, assetKey, out obj, createFunc);

        /// <summary>
        /// 使用assetKey.Path作为key
        /// </summary>
        public static Task<PooledGO> RentGameObjectAsync(this IPoolHub<string> hub, AssetKey assetKey, Func<AssetKey, IObjectPool<PooledGO>> createFunc = null, CancellationToken cancellationToken = default)
            => RentGameObjectAsync(hub, assetKey.Path, assetKey, createFunc, cancellationToken);


        public static PooledGO RentGameObject<TKey>(this IPoolHub<TKey> hub, TKey key, GOPoolDef definition, Func<GOPoolDef, IObjectPool<PooledGO>> createFunc = null)
        {
            return hub.GetOrCreatePool(key, definition, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal)?.Rent();
        }

        public static PooledHandle<PooledGO> RentGameObject<TKey>(this IPoolHub<TKey> hub, TKey key, GOPoolDef definition, out PooledGO obj, Func<GOPoolDef, IObjectPool<PooledGO>> createFunc = null)
        {
            var pool = hub.GetOrCreatePool(key, definition, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledHandle<PooledGO>(obj, pool);
            }
            obj = null;
            return default;
        }

        public static Task<PooledGO> RentGameObjectAsync<TKey>(this IPoolHub<TKey> hub, TKey key, GOPoolDef definition, Func<GOPoolDef, IObjectPool<PooledGO>> createFunc = null, CancellationToken cancellationToken = default)
        {
            var pool = hub.GetOrCreatePool(key, definition, createFunc ?? GameObjectPool.CreateGameObjectFactoryInternal);
            if (pool is IAsyncObjectPool<PooledGO> asyncPool)
            {
                return asyncPool.RentAsync(cancellationToken);
            }
            else
            {
                return Task.FromResult(pool?.Rent());
            }
        }

        /// <summary>
        /// 使用definition作为key
        /// </summary>
        public static PooledGO RentGameObject(this IPoolHub<GOPoolDef> hub, GOPoolDef definition, Func<GOPoolDef, IObjectPool<PooledGO>> createFunc = null)
            => RentGameObject(hub, definition, definition, createFunc);

        /// <summary>
        /// 使用definition作为key
        /// </summary>
        public static PooledHandle<PooledGO> RentGameObject(this IPoolHub<GOPoolDef> hub, GOPoolDef definition, out PooledGO obj, Func<GOPoolDef, IObjectPool<PooledGO>> createFunc = null)
            => RentGameObject(hub, definition, definition, out obj, createFunc);

        /// <summary>
        /// 使用definition作为key
        /// </summary>
        public static Task<PooledGO> RentGameObjectAsync(this IPoolHub<GOPoolDef> hub, GOPoolDef definition, Func<GOPoolDef, IObjectPool<PooledGO>> createFunc = null, CancellationToken cancellationToken = default)
            => RentGameObjectAsync(hub, definition, definition, createFunc, cancellationToken);

    }
}
#endif