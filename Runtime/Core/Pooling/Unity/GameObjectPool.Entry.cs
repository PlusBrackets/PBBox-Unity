/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.Events;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{

    public sealed partial class GameObjectPool
    {
        private PooledGameObject _oldestActiveObject;
        private PooledGameObject _newestActiveObject;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void AddEntryToLastLinked(PooledGameObject entry)
        {
            if (_newestActiveObject != null)
            {
                _newestActiveObject.Next = entry;
                entry.Previous = _newestActiveObject;
            }
            _newestActiveObject = entry;
            if (_oldestActiveObject == null)
            {
                _oldestActiveObject = entry;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RemoveEntryFromLinked(PooledGameObject entry)
        {
            if (_oldestActiveObject == entry)
            {
                _oldestActiveObject = entry.Next;
            }
            if (_newestActiveObject == entry)
            {
                _newestActiveObject = entry.Previous;
            }
            if (entry.Previous != null)
            {
                entry.Previous.Next = entry.Next;
            }
            if (entry.Next != null)
            {
                entry.Next.Previous = entry.Previous;
            }
            entry.Previous = null;
            entry.Next = null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private PooledGameObject CreateEntry()
        {
            var prefab = _prefab != null ? _prefab : _prefab = _prefabHandle?.GetOrLoad();
            if (prefab == null)
            {
                throw new InvalidOperationException("Prefab is null.");
            }
            var obj = GameObject.Instantiate(prefab, _idleRoot);
            return CreateEntryInternal(obj);
        }

        private async Task<PooledGameObject> CreateEntryAsync(CancellationToken cancellationToken)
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private PooledGameObject CreateEntryInternal(GameObject obj)
        {
            obj.SetActive(false);
            var entry = new PooledGameObject(obj);
            _onCreate?.Invoke(entry);
            var handler = entry.CacheHandler();
            if (handler != null)
            {
                handler.OnCreateAsPoolable();
                if (handler is IPoolHolder poolHolder)
                {
                    poolHolder.BindPool(this, entry);
                }
            }
            if (_isTrackActiveItemDestroy)
            {
                entry.SubscribeOnDestroyInternal(OnItemDestory);
            }
            return entry;
        }

        private void OnItemDestory(GameObject obj)
        {
            if (_activeItems.Remove(obj, out var entry))
            {
                RemoveEntryFromLinked(entry);
                entry.DisposeInternal();
            }
        }

        private void DestoryEntry(PooledGameObject entry)
        {
            var go = entry.GameObject;
            RemoveEntryFromLinked(entry);
            entry.DisposeInternal();
            if (go != null)
            {
                GameObject.Destroy(go);
            }
        }

    }
    
}

#endif