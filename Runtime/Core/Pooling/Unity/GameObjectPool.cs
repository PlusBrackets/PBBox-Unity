/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using PBBox.Core.AssetManagement;
using PBBox.Core.Events;
using PBBox.Core.Timing;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{
    public class GameObjectPool<T> : IObjectPool<T>, IObjectPool, ITimeoutCleanupPool, IDisposable where T : Component
    {
        private sealed class PoolEntry : IDisposable
        {
            public GameObject Go;
            public T Comp;
            public IObjectPoolHolder PoolHolder { get; private set; }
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
                    PoolHolder = (Comp as IObjectPoolHolder) ?? Go.GetComponent<IObjectPoolHolder>();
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
                PoolHolder = (Comp as IObjectPoolHolder) ?? Go.GetComponent<IObjectPoolHolder>();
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

        private ObjectPool<PoolEntry> _pool;
        private Dictionary<GameObject, PoolEntry> _activeItems = new Dictionary<GameObject, PoolEntry>(ReferenceComparer<GameObject>.Instance);
        private readonly GameObject _prefab;
        private readonly AssetHandle<GameObject> _prefabHandle;
        private readonly bool _isGoActiveOnRent;
        private readonly bool _isGoUnactiveOnReturn;
        private readonly bool _trackActiveItemDestroy;

        private bool _cacheHolder = true;
        private bool _cacheRents = true;
        private bool _cacheReturns = true;
        private bool _destroyActiveItemsOnDispose = false;
        private Transform _idleRoot;

        public int Count => _pool.Count;
        public int ActiveCount => _activeItems.Count;
        public int TotalCount => _pool.Count + _activeItems.Count;
        /// <summary>
        /// 获取对象池使用的预制体，若AssetHandler未加载，则返回null。
        /// </summary>
        public GameObject Prefab => _prefab ?? _prefabHandle?.Asset;

        public bool IsDisposed { get; private set; } = false;

        IClock ITimeoutCleanupPool.Clock => ((ITimeoutCleanupPool)_pool).Clock;
        public float IdleTimeout => _pool.IdleTimeout;
        public int ClearExpiredMaxDestroyCount => _pool.ClearExpiredMaxDestroyCount;
        bool ITimeoutCleanupPool.IsRegisteredAutoClearn { get; set; } = false;

        public GameObjectPool(GameObject prefab, bool isGoActiveOnRent = true, bool isGoUnactiveOnReturn = true, bool trackActiveItemDestroy = false, int initialCapacity = 10, int maxSize = 10000)
        {
            _prefab = prefab;
            _prefabHandle = null;
            _isGoActiveOnRent = isGoActiveOnRent;
            _isGoUnactiveOnReturn = isGoUnactiveOnReturn;
            _trackActiveItemDestroy = trackActiveItemDestroy;
            _pool = new ObjectPool<PoolEntry>(CreateEntry, null, null, DestoryEntry, initialCapacity, maxSize);
        }

        public GameObjectPool(AssetKey assetKey, bool isGoActiveOnRent = true, bool isGoUnactiveOnReturn = true, bool trackActiveItemDestroy = false, int initialCapacity = 10, int maxSize = 10000)
        {
            _prefab = null;
            _prefabHandle = new AssetHandle<GameObject>(assetKey);
            _isGoActiveOnRent = isGoActiveOnRent;
            _isGoUnactiveOnReturn = isGoUnactiveOnReturn;
            _trackActiveItemDestroy = trackActiveItemDestroy;
            _pool = new ObjectPool<PoolEntry>(CreateEntry, null, null, DestoryEntry, initialCapacity, maxSize);
        }

        /// <summary>
        /// 使用AssetKey构造的对象池时，可选异步预加载资源
        /// </summary>
        /// <returns></returns>
        public async Task<GameObjectPool<T>> PreloadAssetAsync()
        {
            if (_prefabHandle == null)
            {
                return this;
            }
            await _prefabHandle.GetOrLoadAsync();
            return this;
        }

        /// <summary>
        /// 使用AssetKey构造的对象池时，可选预加载资源
        /// </summary>
        /// <returns></returns>
        public GameObjectPool<T> PreloadAsset()
        {
            if (_prefabHandle == null)
            {
                return this;
            }
            _prefabHandle.GetOrLoad();
            return this;
        }

        /// <summary>
        /// 设置空闲对象的父节点
        /// </summary>
        /// <param name="root"></param>
        /// <returns></returns>
        public GameObjectPool<T> SetIdleRoot(Transform root)
        {
            _idleRoot = root;
            return this;
        }

        /// <summary>
        /// 设置超时相关参数
        /// </summary>
        /// <param name="idleTimeoutSec"></param>
        /// <param name="customClock">为空使用默认时间源Clocks.StopwatchCached</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameObjectPool<T> SetTimeoutParam(float idleTimeoutSec, IClock customClock = null)
        {
            _pool.SetTimeoutParam(idleTimeoutSec, customClock);
            return this;
        }

        /// <summary>
        /// 设置每次修剪时最大销毁对象比例或数量，比例优先于固定数量，设置为null表示不使用比例
        /// </summary>
        /// <param name="expriedMaxDestroyRatio"></param>
        /// <param name="trimMaxDestroyCount"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameObjectPool<T> SetExpriedMaxDestroyCount(float? expriedMaxDestroyRatio, int trimMaxDestroyCount = int.MaxValue)
        {
            _pool.SetExpriedMaxDestroyCount(expriedMaxDestroyRatio, trimMaxDestroyCount);
            return this;
        }

        /// <summary>
        /// 设置是否自动清理超时对象
        /// </summary>
        /// <param name="enable"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameObjectPool<T> SetAutoClearExpried(bool enable)
        {
            ((ITimeoutCleanupPool)_pool).SetAutoClearExpried(enable);
            return this;
        }

        /// <summary>
        /// 设置在释放池时是否销毁激活的对象
        /// </summary>
        /// <param name="destroy"></param>
        /// <returns></returns>
        public GameObjectPool<T> SetDestroyActiveItemsOnDispose(bool destroy)
        {
            _destroyActiveItemsOnDispose = destroy;
            return this;
        }

        private PoolEntry CreateEntry()
        {
            var prefab = _prefab ?? _prefabHandle?.GetOrLoad();
            if (prefab == null)
            {
                throw new InvalidOperationException(Log.FetalErrorException.DecoMessage("Prefab is Null.", $"GameObjectPool<{typeof(T).Name}>", Log.PBBoxLoggerName));
            }
            var obj = GameObject.Instantiate(prefab, _idleRoot);
            obj.SetActive(false);
            var entry = new PoolEntry(obj);
            if(entry.Comp == null)
            {
                DestoryEntry(entry);
                throw new InvalidOperationException(Log.FetalErrorException.DecoMessage("Can not find component of type T on the instantiated GameObject.", $"GameObjectPool<{typeof(T).Name}>", Log.PBBoxLoggerName));
            }
            entry.CacheComps(ref _cacheHolder, ref _cacheRents, ref _cacheReturns);
            entry.PoolHolder?.BindPool(this, entry.Comp);
            if (_trackActiveItemDestroy)
            {
                entry.SubscribeOnDestroy(OnItemDestory);
            }
            return entry;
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

        public void PreCreate(int count, Action<T> onPreCreate = null)
        {
            _pool.PreCreate(count, (entry) =>
            {
                onPreCreate?.Invoke(entry.Comp);
            });
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent()
        {
            var entry = _pool.Rent();
            if (entry.Go == null)
            {
                Log.Warning($"Rented entry has null GameObject, attempting to retry.", $"GameObjectPool<{typeof(T).Name}>", Log.PBBoxLoggerName);
                int tryCount = _pool.Count + 1;
                for (int i = 0; i < tryCount; i++)
                {
                    entry = _pool.Rent();
                    if (entry.Go != null)
                    {
                        break;
                    }
                }
                if (entry.Go == null)
                {
                    Log.Error($"Failed to rent a valid GameObject after {tryCount} attempts.", $"GameObjectPool<{typeof(T).Name}>", Log.PBBoxLoggerName);
                    return null;
                }
            }
            if (entry.RentHandlers != null)
            {
                for (int i = 0; i < entry.RentHandlers.Length; i++)
                {
                    entry.RentHandlers[i].OnRentFromPool();
                }
            }
            _activeItems.Add(entry.Go, entry);
            if (_isGoActiveOnRent && entry.Go.activeSelf == false)
            {
                entry.Go.SetActive(true);
            }
            return entry.Comp;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Return(T comp) => Return(comp, false);

        /// <summary>
        /// 将对象归还到对象池中，并根据 needRefreshCache 决定是否刷新池化对象回调接口缓存
        /// <param name="comp"></param>
        /// <param name="needRefreshHandlerCache"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Return(T comp, bool needRefreshHandlerCache = false)
        {
            if (!_activeItems.Remove(comp.gameObject, out var entry))
            {
                Log.Error($"Attempted to return an object that is not in the active items: {comp}", $"GameObjectPool<{typeof(T).Name}>", Log.PBBoxLoggerName);
                return;
            }
            if (needRefreshHandlerCache)
            {
                entry.PoolHolder.SafeNullUnityObject()?.BindPool(null, null);
                entry.RefreshCache();
                entry.PoolHolder?.BindPool(this, entry.Comp);
            }
            if (entry.ReturnHandlers != null)
            {
                for (int i = 0; i < entry.ReturnHandlers.Length; i++)
                {
                    entry.ReturnHandlers[i].OnReturnToPool();
                }
            }
            if (_isGoUnactiveOnReturn && entry.Go.activeSelf)
            {
                entry.Go.SetActive(false);
            }
            entry.Go.transform.SetParent(_idleRoot);
            _pool.Return(entry);
        }

        private void OnItemDestory(PoolEntry entry)
        {
            _activeItems.Remove(entry.Go);
            entry.Dispose();
        }

        /// <summary>
        /// 停止对指定对象的活动状态跟踪，并将其从活动对象列表中移除
        /// </summary>
        /// <param name="comp"></param>
        /// <returns></returns>
        public bool StopActivityTracking(T comp)
        {
            if (!_activeItems.Remove(comp.gameObject, out var entry))
            {
                return false;
            }
            entry.Dispose();
            return true;
        }

        void IObjectPool.PreCreate(int count) => PreCreate(count, null);
        void IObjectPool.Return(object obj) => Return((T)obj);

        public void Clear()
        {
            _pool.Clear();
        }

        public int ClearExpired(int maxDestroyCount = int.MaxValue)
        {
            return _pool.ClearExpired(maxDestroyCount);
        }

        /// <summary>
        /// 释放对象池及其所有资源，根据配置决定是否销毁仍在活动状态的对象
        /// </summary>
        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            foreach (var kvp in _activeItems)
            {
                if (_destroyActiveItemsOnDispose)
                {
                    DestoryEntry(kvp.Value);
                }
                else
                {
                    kvp.Value.Dispose();
                }
            }
            _pool.Dispose();
            _activeItems.Clear();
            _prefabHandle?.Dispose();
            _pool = null;
            _activeItems = null;
        }
    }
}
#endif