/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.Events;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{
    public sealed partial class GameObjectPool<T> where T : Component
    {
        private PoolEntry CreateEntry()
        {
            var prefab = _prefab != null ? _prefab : _prefab = _prefabHandle?.GetOrLoad();
            if (prefab == null)
            {
                throw new InvalidOperationException("Prefab is null.");
            }
            var obj = GameObject.Instantiate(prefab, _idleRoot);
            obj.SetActive(false);
            var entry = new PoolEntry(obj);
            if (entry.Comp == null)
            {
                DestoryEntry(entry);
                throw new InvalidOperationException("Can not find component of type T on the instantiated GameObject.");
            }
            entry.CacheComps(ref _cacheHolder, ref _cacheRents, ref _cacheReturns);
            entry.PoolHolder?.BindPool(this, entry.Comp);
            if (_isTrackActiveItemDestroy)
            {
                entry.SubscribeOnDestroy(OnItemDestory);
            }
            _onCreate?.Invoke(entry.Comp);
            return entry;
        }

        private async Task<PoolEntry> CreateEntryAsync(CancellationToken cancellationToken)
        {
            var prefab = _prefab != null ? _prefab : _prefab = await _prefabHandle?.GetOrLoadAsync();
            if (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
            if (prefab == null)
            {
                throw new InvalidOperationException("Prefab is null.");
            }
            var objs = await GameObject.InstantiateAsync(prefab, _idleRoot);
            if (objs != null && objs.Length > 0)
            {
                var obj = objs[0];
                return CreateEntryInternal(obj);
            }
            return null;
        }

        private PoolEntry CreateEntryInternal(GameObject obj)
        {
            obj.SetActive(false);
            var entry = new PoolEntry(obj);
            if (entry.Comp == null)
            {
                DestoryEntry(entry);
                throw new InvalidOperationException("Can not find component of type T on the instantiated GameObject.");
            }
            entry.CacheComps(ref _cacheHolder, ref _cacheRents, ref _cacheReturns);
            entry.PoolHolder?.BindPool(this, entry.Comp);
            if (_isTrackActiveItemDestroy)
            {
                entry.SubscribeOnDestroy(OnItemDestory);
            }
            _onCreate?.Invoke(entry.Comp);
            return entry;
        }
        
        private void OnItemDestory(PoolEntry entry)
        {
            _activeItems.Remove(entry.Go);
            entry.Dispose();
        }


        private void DestoryEntry(PoolEntry entry)
        {
            var go = entry.Go;
            entry.Dispose();
            if (go != null)
            {
                GameObject.Destroy(go);
            }
        }

        private sealed class PoolEntry : IDisposable
        {
            public GameObject Go;
            public T Comp;
            public IPoolHolder PoolHolder { get; private set; }
            public IPoolRentHandler[] RentHandlers { get; private set; }
            public IPoolReturnHandler[] ReturnHandlers { get; private set; }
            public EventSubscription OnDestroySubscription { get; private set; }

            public PoolEntry(GameObject go)
            {
                Go = go;
                Comp = go.GetComponent<T>();
            }

            public void CacheComps(ref bool cacheHolder, ref bool cacheRents, ref bool cacheReturns)
            {
                if (cacheHolder)
                {
                    PoolHolder = (Comp as IPoolHolder) ?? Go.GetComponent<IPoolHolder>();
                    cacheHolder = PoolHolder != null;
                }
                if (cacheRents)
                {
                    RentHandlers = Go.GetComponents<IPoolRentHandler>();
                    cacheRents = RentHandlers != null && RentHandlers.Length > 0;
                }
                if (cacheReturns)
                {
                    ReturnHandlers = Go.GetComponents<IPoolReturnHandler>();
                    cacheReturns = ReturnHandlers != null && ReturnHandlers.Length > 0;
                }
            }

            public void SubscribeOnDestroy(Action<PoolEntry> onDestroy)
            {
                OnDestroySubscription = Go.OnDestroyedEvent().Subscribe(_ => onDestroy(this));
            }

            public void RefreshCache()
            {
                PoolHolder = (Comp as IPoolHolder) ?? Go.GetComponent<IPoolHolder>();
                RentHandlers = Go.GetComponents<IPoolRentHandler>();
                ReturnHandlers = Go.GetComponents<IPoolReturnHandler>();
            }

            public void Dispose()
            {
                OnDestroySubscription.Dispose();
                PoolHolder.SafeNullUnityObject()?.BindPool(null, null);
                Go = null;
                Comp = null;
                PoolHolder = null;
                RentHandlers = null;
                ReturnHandlers = null;
            }
        }
    }
}

#endif