/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.AssetManagement;
using PBBox.Core.Timing;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{

    /// <summary>
    /// <para>Unity GameObject对象池</para>
    /// <para>当前层的Components可通过IPoolRentHandler, IPoolReturnHandler接口参与对象池的租用和归还流程</para>
    /// <para>支持单个IPoolHolder组件绑定到对象池</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public sealed partial class GameObjectPool<T> : IObjectPool<T>, IAsyncObjectPool<T>, IObjectPool, ITimeoutCleanupPool, IDisposable where T : Component
    {
        #region Fields
        private ObjectPool<PoolEntry> _pool;
        private Dictionary<GameObject, PoolEntry> _activeItems = new Dictionary<GameObject, PoolEntry>();
        private GameObject _prefab;
        private readonly AssetRef<GameObject> _prefabHandle;
        private readonly bool _isActiveObjOnRent;
        private readonly bool _isUnactiveObjOnReturn;
        private readonly bool _isTrackActiveItemDestroy;
        private Action<T> _onCreate;

        private bool _cacheHolder = true;
        private bool _cacheRents = true;
        private bool _cacheReturns = true;
        private bool _IsDestroyActiveItemsOnPoolDispose = false;
        private Transform _idleRoot;

        public int Count => _pool.Count;
        public int ActiveCount => _activeItems.Count;
        public int TotalCount => _pool.Count + _activeItems.Count;
        /// <summary>
        /// 获取对象池使用的预制体，若AssetHandler未加载，则返回null。
        /// </summary>
        public GameObject Prefab => _prefab;

        public bool IsDisposed { get; private set; } = false;

        IClock ITimeoutCleanupPool.Clock => ((ITimeoutCleanupPool)_pool).Clock;
        public float IdleTimeout => _pool.IdleTimeout;
        public int ClearExpiredMaxDestroyCount => _pool.ClearExpiredMaxDestroyCount;
        bool ITimeoutCleanupPool.IsRegisteredAutoClearn { get; set; } = false;

        #endregion

        #region Constructors

        public GameObjectPool(GameObject prefab, Action<T> onCreate = null, bool isActiveObjOnRent = true, bool isUnactiveObjOnReturn = true, bool isTrackActiveItemDestroy = false, int initialCapacity = 10, int maxSize = 10000)
        {
            _prefab = prefab;
            _prefabHandle = null;
            _onCreate = onCreate;
            _isActiveObjOnRent = isActiveObjOnRent;
            _isUnactiveObjOnReturn = isUnactiveObjOnReturn;
            _isTrackActiveItemDestroy = isTrackActiveItemDestroy;
            _pool = new ObjectPool<PoolEntry>(CreateEntryAsync, CreateEntry, null, null, DestoryEntry, initialCapacity, maxSize);
        }

        public GameObjectPool(AssetKey assetKey, Action<T> onCreate = null, bool isActiveObjOnRent = true, bool isUnactiveObjOnReturn = true, bool isTrackActiveItemDestroy = false, int initialCapacity = 10, int maxSize = 10000)
        {
            _prefab = null;
            _prefabHandle = new AssetRef<GameObject>(assetKey);
            _onCreate = onCreate;
            _isActiveObjOnRent = isActiveObjOnRent;
            _isUnactiveObjOnReturn = isUnactiveObjOnReturn;
            _isTrackActiveItemDestroy = isTrackActiveItemDestroy;
            _pool = new ObjectPool<PoolEntry>(CreateEntryAsync, CreateEntry, null, null, DestoryEntry, initialCapacity, maxSize);
        }

        public GameObjectPool(GameObject prefab, GameObjectPoolParams poolParams, Action<T> onCreate = null)
        {
            _prefab = prefab;
            _prefabHandle = null;
            _onCreate = onCreate;
            _isActiveObjOnRent = poolParams.IsActiveObjOnRent;
            _isUnactiveObjOnReturn = poolParams.IsUnactiveObjOnReturn;
            _isTrackActiveItemDestroy = poolParams.IsTrackActiveItemDestroy;
            _IsDestroyActiveItemsOnPoolDispose = poolParams.IsDestroyActiveItemsOnPoolDispose;
            _pool = new ObjectPool<PoolEntry>(CreateEntryAsync, CreateEntry, poolParams.InternalParams, null, null, DestoryEntry);
        }

        public GameObjectPool(AssetKey assetKey, GameObjectPoolParams poolParams, Action<T> onCreate = null)
        {
            _prefab = null;
            _prefabHandle = new AssetRef<GameObject>(assetKey);
            _onCreate = onCreate;
            _isActiveObjOnRent = poolParams.IsActiveObjOnRent;
            _isUnactiveObjOnReturn = poolParams.IsUnactiveObjOnReturn;
            _isTrackActiveItemDestroy = poolParams.IsTrackActiveItemDestroy;
            _IsDestroyActiveItemsOnPoolDispose = poolParams.IsDestroyActiveItemsOnPoolDispose;
            _pool = new ObjectPool<PoolEntry>(CreateEntryAsync, CreateEntry, poolParams.InternalParams, null, null, DestoryEntry);
        }

        /// <summary>
        /// 设置空闲对象的父节点
        /// </summary>
        public GameObjectPool<T> SetIdleRoot(Transform root)
        {
            _idleRoot = root;
            return this;
        }

        /// <summary>
        /// 设置超时相关参数
        /// </summary>
        /// <param name="customClock">为空使用默认时间源Clocks.StopwatchCached</param>
        public GameObjectPool<T> SetTimeoutParam(float idleTimeoutSec, IClock customClock = null)
        {
            _pool.SetTimeoutParam(idleTimeoutSec, customClock);
            return this;
        }

        /// <summary>
        /// 设置每次修剪时最大销毁对象比例和数量，比例销毁的最大数量不超过设定数量，设置为null或小于等于0表示不使用比例
        /// </summary>
        public GameObjectPool<T> SetExpriedMaxDestroyCount(float? expriedMaxDestroyRatio, int expriedMaxDestroyCount = int.MaxValue)
        {
            _pool.SetExpriedMaxDestroyCount(expriedMaxDestroyRatio, expriedMaxDestroyCount);
            return this;
        }

        /// <summary>
        /// 设置是否自动清理超时对象
        /// </summary>
        public GameObjectPool<T> SetAutoClearExpried(bool enable)
        {
            ((ITimeoutCleanupPool)_pool).SetAutoClearExpried(enable);
            return this;
        }

        /// <summary>
        /// 设置在释放池时是否销毁激活的对象
        /// </summary>
        public GameObjectPool<T> SetDestroyActiveItemsOnDispose(bool destroy)
        {
            _IsDestroyActiveItemsOnPoolDispose = destroy;
            return this;
        }
        
        #endregion

        public int PreCreate(int count)
        {
            return _pool.PreCreate(count);
        }

        public Task<int> PreCreateAsync(int count, CancellationToken cancellationToken)
        {
            return _pool.PreCreateAsync(count, cancellationToken);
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
                    throw new InvalidOperationException("Failed to rent a valid GameObject after multiple attempts.");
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
            if (_isActiveObjOnRent && entry.Go.activeSelf == false)
            {
                entry.Go.SetActive(true);
            }
            return entry.Comp;
        }

        public async Task<T> RentAsync(CancellationToken cancellationToken)
        {
            var entry = await _pool.RentAsync(cancellationToken);
            if (cancellationToken.IsCancellationRequested || entry == null)
            {
                //成功获取但已取消，归还对象到池中
                if (entry?.Go != null)
                {
                    _pool.Return(entry);
                }
                return null;
            }
            if (entry.Go == null)
            {
                Log.Warning($"Rented entry has null GameObject, attempting to retry.", $"GameObjectPool<{typeof(T).Name}>", Log.PBBoxLoggerName);
                int tryCount = _pool.Count + 1;
                for (int i = 0; i < tryCount; i++)
                {
                    entry = await _pool.RentAsync(cancellationToken);
                    if (cancellationToken.IsCancellationRequested || entry == null)
                    {
                        if (entry?.Go != null)
                        {
                            _pool.Return(entry);
                        }
                        return null;
                    }
                    if (entry.Go != null)
                    {
                        break;
                    }
                }
                if (entry.Go == null)
                {
                    throw new InvalidOperationException("Failed to rent a valid GameObject after multiple attempts.");
                }
            }
            if (entry.RentHandlers != null)
            {
                for (int i = 0; i < entry.RentHandlers.Length; i++)
                {
                    entry.RentHandlers[i].OnRentFromPool();
                }
            }
            if (_isActiveObjOnRent && entry.Go.activeSelf == false)
            {
                entry.Go.SetActive(true);
            }
            _activeItems.Add(entry.Go, entry);
            return entry.Comp;
        }

        /// <summary>
        /// 将对象归还到对象池中，并根据 needRefreshCache 决定是否刷新池化对象回调接口缓存
        /// <param name="comp"></param>
        /// <param name="needRefreshHandlerCache"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return(GameObject obj, bool needRefreshHandlerCache = false)
        {
            if (!_activeItems.Remove(obj, out var entry))
            {
                Log.Error($"Attempted to return an object that is not in the active items: {obj}", obj, $"GameObjectPool<{typeof(T).Name}>", Log.PBBoxLoggerName);
                return false;
            }
            if (needRefreshHandlerCache)
            {
                entry.PoolHolder.SafeNullUnityObject()?.BindPool(null, null);
                entry.RefreshCache();
                entry.PoolHolder?.BindPool(this, entry.Comp);
            }
            if (_isUnactiveObjOnReturn && entry.Go.activeSelf)
            {
                entry.Go.SetActive(false);
            }
            if (entry.ReturnHandlers != null)
            {
                for (int i = 0; i < entry.ReturnHandlers.Length; i++)
                {
                    entry.ReturnHandlers[i].OnReturnToPool();
                }
            }
            entry.Go.transform.SetParent(_idleRoot);
            return _pool.Return(entry);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return(T comp, bool needRefreshHandlerCache = false)
        {
            return Return(comp.gameObject, needRefreshHandlerCache);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return(T comp) => Return(comp, false);

        bool IObjectPool.Return(object obj)
        {
            if (obj is GameObject go)
            {
                return Return(go);
            }
            else if (obj is T comp)
            {
                return Return(comp);
            }
            return false;
        }

        public bool IsActiveItem(T comp) => _activeItems.ContainsKey(comp.gameObject);

        public bool IsActiveItem(GameObject obj) => _activeItems.ContainsKey(obj);

        /// <summary>
        /// 停止对指定对象的活动状态跟踪，并将其从活动对象列表中移除
        /// </summary>
        public bool StopActivityTracking(T comp) => StopActivityTracking(comp.gameObject);

        /// <summary>
        /// 停止对指定对象的活动状态跟踪，并将其从活动对象列表中移除
        /// </summary>
        public bool StopActivityTracking(GameObject obj)
        {
            if (!_activeItems.Remove(obj, out var entry))
            {
                return false;
            }
            entry.Dispose();
            return true;
        }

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
                if (_IsDestroyActiveItemsOnPoolDispose)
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