/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using PBBox.Core.Pooling.Unity;

namespace PBBox.Core.Pooling
{
    [AutoStaticsCleanup]
    public static partial class ObjectPool
    {
        internal static GameObjectPool<T> CreateGameObjectFactory<T>(GameObject prefab) where T : Component
        {
            return new GameObjectPool<T>(prefab,isGoActiveOnRent: true, isGoUnactiveOnReturn: true, trackActiveItemDestroy: false);
        }
    }
}
 #endif