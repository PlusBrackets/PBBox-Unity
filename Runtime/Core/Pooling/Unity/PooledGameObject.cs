/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using PBBox.Core.Events;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{
    public sealed class PooledGameObject:IPooledVersion
    {
        private EventSubscription _onDestroySubscription;

        public GameObject GameObject { get; private set; }
        public IPooledGameObjectHandler Handler { get; private set; }
        public int Version { get; private set; } = 0;

        internal PooledGameObject Previous;
        internal PooledGameObject Next;

        public PooledGameObject(GameObject go)
        {
            GameObject = go;
            Handler = go.GetComponent<IPooledGameObjectHandler>();
        }

        internal void SubscribeOnDestroyInternal(Action<GameObject> onDestroy)
        {
            _onDestroySubscription = GameObject.OnDestroyedEvent().Subscribe(onDestroy);
        }


        internal void DisposeInternal()
        {
            _onDestroySubscription.Dispose();
            if (Handler is IPoolHolder poolHolder)
            {
                poolHolder.NullIfDestroyed()?.BindPool(null, null);
            }
            GameObject = null;
            Handler = null;
            Version++;
        }

        void IPooledVersion.IncrementVersion()
        {
            Version++;
        }
    }
}