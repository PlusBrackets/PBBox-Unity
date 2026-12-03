/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using PBBox.Core.AssetManagement;
using PBBox.Core.Timing;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{
    [Serializable]
    public struct GameObjectPoolParams
    {
        public static readonly GameObjectPoolParams Default = new GameObjectPoolParams
        {
            IsGoActiveOnRent = true,
            IsGoUnactiveOnReturn = true,
            TrackActiveItemDestroy = false,
            DestroyActiveItemsOnDispose = false,
            InternalParams = ObjectPoolParams.Default
        };

        public bool IsGoActiveOnRent;
        public bool IsGoUnactiveOnReturn;
        public bool TrackActiveItemDestroy;
        public bool DestroyActiveItemsOnDispose;

        public ObjectPoolParams InternalParams;

    }
}
#endif