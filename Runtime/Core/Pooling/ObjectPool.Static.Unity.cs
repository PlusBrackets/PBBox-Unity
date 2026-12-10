/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using PBBox.Core.Pooling.Unity;
using PBBox.Core.AssetManagement;
using PBBox.Core.Timing;

namespace PBBox.Core.Pooling
{
    [AutoStaticsCleanup]
    public static partial class ObjectPool
    {
        public static GameObjectPoolParams DefaultGameObjectPoolParams => new GameObjectPoolParams
        {
            IsActiveObjOnRent = true,
            IsUnactiveObjOnReturn = true,
            IsTrackActiveItemDestroy = false,
            IsDestroyActiveItemsOnPoolDispose = true,
            IsRecycleOldestWhenFull = false,
            InternalParams = new ObjectPoolParams
            {
                InitialCapacity = 10,
                MaxSize = 10000,
                IdleTimeoutSec = 600f,
                ClockType = Clocks.ClockType.Default,
                ExpriedMaxDestroyRatio = 0.3f,
                ExpriedMaxDestroyCount = 60,
                IsAutoClearExpried = true,
            }
        };

        internal static GameObjectPool CreateGameObjectFactoryInternal(GameObject prefab)
        {
            return new GameObjectPool(prefab, DefaultGameObjectPoolParams);
        }

        internal static GameObjectPool CreateGameObjectFactoryInternal(AssetKey assetKey)
        {
            return new GameObjectPool(assetKey, DefaultGameObjectPoolParams);
        }

        internal static IObjectPool<PooledGameObject> CreateGameObjectFactoryInternal(GameObjectPoolDefinition definition)
        {
            return definition.CustomFactory != null ? definition.CustomFactory.CreatePool(definition) : new GameObjectPool(definition);
        }

    }
}
 #endif