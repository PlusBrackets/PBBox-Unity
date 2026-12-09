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
    public sealed partial class GameObjectPool : IObjectPool<PooledGameObject>, IAsyncObjectPool<PooledGameObject>, IObjectPool, ITimeoutCleanupPool, IDisposable
    {
        #region Fields
        private ObjectPool<PooledGameObject> _pool;
        private Dictionary<GameObject, PooledGameObject> _activeItems = new Dictionary<GameObject, PooledGameObject>();
        private GameObject _prefab;
        private readonly AssetRef<GameObject> _prefabHandle;
        private readonly bool _isActiveObjOnRent;
        private readonly bool _isUnactiveObjOnReturn;
        private readonly bool _isTrackActiveItemDestroy;
        private readonly bool _isRecycleOldestWhenFull;
        private readonly int _maxSize;
        private Action<PooledGameObject> _onCreate;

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

        public GameObjectPool(GameObject prefab, Action<PooledGameObject> onCreate = null, bool isActiveObjOnRent = true, bool isUnactiveObjOnReturn = true, bool isTrackActiveItemDestroy = false, int initialCapacity = 10, int maxSize = 10000, bool isRecycleOldestWhenFull = false)
        {
            _prefab = prefab;
            _prefabHandle = null;
            _onCreate = onCreate;
            _isActiveObjOnRent = isActiveObjOnRent;
            _isUnactiveObjOnReturn = isUnactiveObjOnReturn;
            _isTrackActiveItemDestroy = isTrackActiveItemDestroy;
            _isRecycleOldestWhenFull = isRecycleOldestWhenFull;
            _maxSize = _isRecycleOldestWhenFull ? maxSize : int.MaxValue;
            _pool = new ObjectPool<PooledGameObject>(CreateEntryAsync, CreateEntry, null, null, DestoryEntry, initialCapacity, maxSize);
        }

        public GameObjectPool(AssetKey assetKey, Action<PooledGameObject> onCreate = null, bool isActiveObjOnRent = true, bool isUnactiveObjOnReturn = true, bool isTrackActiveItemDestroy = false, int initialCapacity = 10, int maxSize = 10000, bool isRecycleOldestWhenFull = false)
        {
            _prefab = null;
            _prefabHandle = new AssetRef<GameObject>(assetKey);
            _onCreate = onCreate;
            _isActiveObjOnRent = isActiveObjOnRent;
            _isUnactiveObjOnReturn = isUnactiveObjOnReturn;
            _isTrackActiveItemDestroy = isTrackActiveItemDestroy;
            _isRecycleOldestWhenFull = isRecycleOldestWhenFull;
            _maxSize = _isRecycleOldestWhenFull ? maxSize : int.MaxValue;
            _pool = new ObjectPool<PooledGameObject>(CreateEntryAsync, CreateEntry, null, null, DestoryEntry, initialCapacity, maxSize);
        }

        private GameObjectPool(GameObjectPoolParams poolParams, Action<PooledGameObject> onCreate)
        {
            _onCreate = onCreate;
            _isActiveObjOnRent = poolParams.IsActiveObjOnRent;
            _isUnactiveObjOnReturn = poolParams.IsUnactiveObjOnReturn;
            _isTrackActiveItemDestroy = poolParams.IsTrackActiveItemDestroy;
            _IsDestroyActiveItemsOnPoolDispose = poolParams.IsDestroyActiveItemsOnPoolDispose;
            _isRecycleOldestWhenFull = poolParams.IsRecycleOldestWhenFull;
            _maxSize = _isRecycleOldestWhenFull ? poolParams.InternalParams.MaxSize : int.MaxValue;
            var internalparams = poolParams.InternalParams;
            internalparams.IsAutoClearExpried = false;
            _pool = new ObjectPool<PooledGameObject>(CreateEntryAsync, CreateEntry, internalparams, null, null, DestoryEntry);
            if(poolParams.InternalParams.IsAutoClearExpried)
            {
                SetAutoClearExpried(true);
            }
        }

        public GameObjectPool(GameObject prefab, GameObjectPoolParams poolParams, Action<PooledGameObject> onCreate = null)
        :this(poolParams, onCreate)
        {
            _prefab = prefab;
            _prefabHandle = null;
        }

        public GameObjectPool(AssetKey assetKey, GameObjectPoolParams poolParams, Action<PooledGameObject> onCreate = null)
        :this(poolParams, onCreate)
        {
            _prefab = null;
            _prefabHandle = new AssetRef<GameObject>(assetKey);
        }

        public GameObjectPool(GameObjectPoolDefinition definition, Action<PooledGameObject> onCreate = null)
        :this(definition.PoolParams, onCreate)
        {
            _prefab = definition.Prefab;
            _prefabHandle = definition.AssetKey.IsValid ? new AssetRef<GameObject>(definition.AssetKey) : null;
        }

        /// <summary>
        /// 设置空闲对象的父节点
        /// </summary>
        public GameObjectPool SetIdleRoot(Transform root)
        {
            _idleRoot = root;
            return this;
        }

        /// <summary>
        /// 设置超时相关参数
        /// </summary>
        /// <param name="customClock">为空使用默认时间源Clocks.StopwatchCached</param>
        public GameObjectPool SetTimeoutParam(float idleTimeoutSec, IClock customClock = null)
        {
            _pool.SetTimeoutParam(idleTimeoutSec, customClock);
            return this;
        }

        /// <summary>
        /// 设置每次修剪时最大销毁对象比例和数量，比例销毁的最大数量不超过设定数量，设置为null或小于等于0表示不使用比例
        /// </summary>
        public GameObjectPool SetExpriedMaxDestroyCount(float? expriedMaxDestroyRatio, int expriedMaxDestroyCount = int.MaxValue)
        {
            _pool.SetExpriedMaxDestroyCount(expriedMaxDestroyRatio, expriedMaxDestroyCount);
            return this;
        }

        /// <summary>
        /// 设置是否自动清理超时对象
        /// </summary>
        public GameObjectPool SetAutoClearExpried(bool enable)
        {
            ((ITimeoutCleanupPool)this).SetAutoClearExpried(enable);
            return this;
        }

        /// <summary>
        /// 设置在释放池时是否销毁激活的对象
        /// </summary>
        public GameObjectPool SetDestroyActiveItemsOnDispose(bool destroy)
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
        public PooledGameObject Rent()
        {
            if (_isRecycleOldestWhenFull && _activeItems.Count >= _maxSize)
            {
                if (_oldestActiveObject != null)
                {
                    Return(_oldestActiveObject.GameObject);
                }
                else
                {
                    throw new InvalidOperationException("No oldest active object to recycle, but active count is full.");
                }
            }
            var entry = _pool.Rent();
            if (entry.GameObject == null)
            {
                // 保险起见，尝试从池中重新获取有效的 GameObject
                Log.Warning($"Rented entry has null GameObject, attempting to retry.", $"GameObjectPool", Log.PBBoxLoggerName);
                int tryCount = _pool.Count + 1;
                for (int i = 0; i < tryCount; i++)
                {
                    entry = _pool.Rent();
                    if (entry.GameObject != null)
                    {
                        break;
                    }
                }
                if (entry.GameObject == null)
                {
                    throw new InvalidOperationException("Failed to rent a valid GameObject after multiple attempts.");
                }
            }
            return RentInternal(entry);
        }

        public async Task<PooledGameObject> RentAsync(CancellationToken cancellationToken)
        {
            if (_isRecycleOldestWhenFull && _activeItems.Count >= _maxSize && !cancellationToken.IsCancellationRequested)
            {
                if (_oldestActiveObject != null)
                {
                    Return(_oldestActiveObject.GameObject);
                }
                else
                {
                    throw new InvalidOperationException("No oldest active object to recycle, but active count is full.");
                }
            }
            var entry = await _pool.RentAsync(cancellationToken);
            if (entry == null)
            {
                return null;
            }
            else if (cancellationToken.IsCancellationRequested)
            {
                if (entry.GameObject != null)
                {
                    _pool.Return(entry);
                }
                return null;
            }
            if (entry.GameObject == null)
            {
                Log.Warning($"Rented entry has null GameObject, attempting to retry.", $"GameObjectPool", Log.PBBoxLoggerName);
                int tryCount = _pool.Count + 1;
                for (int i = 0; i < tryCount; i++)
                {
                    entry = await _pool.RentAsync(cancellationToken);
                    if (entry == null)
                    {
                        return null;
                    }
                    else if (cancellationToken.IsCancellationRequested)
                    {
                        if (entry.GameObject != null)
                        {
                            _pool.Return(entry);
                        }
                        return null;
                    }
                    if (entry.GameObject != null)
                    {
                        break;
                    }
                }
                if (entry.GameObject == null)
                {
                    throw new InvalidOperationException("Failed to rent a valid GameObject after multiple attempts.");
                }
            }
            return RentInternal(entry);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private PooledGameObject RentInternal(PooledGameObject entry)
        {
            bool isActiveObjOnRent = _isActiveObjOnRent;
            if (entry.Handler != null)
            {
                isActiveObjOnRent = entry.Handler.IsActiveObjOnRentOverride ?? _isActiveObjOnRent;
                if (entry.Handler is IPoolRentHandler rentHandler)
                {
                    rentHandler.OnRentFromPool();
                }
            }
            var go = entry.GameObject;
            _activeItems.Add(go, entry);
            AddEntryToLastLinked(entry);
            if (isActiveObjOnRent && go.activeSelf == false)
            {
                go.SetActive(true);
            }
            return entry;
        }

        /// <summary>
        /// 将对象归还到对象池中，并根据 needRefreshCache 决定是否刷新池化对象回调接口缓存
        /// <param name="comp"></param>
        /// <param name="needRefreshHandlerCache"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return(GameObject obj)
        {
            if (!_activeItems.Remove(obj, out var entry))
            {
                Log.Error($"Attempted to return an object that is not in the active items: {obj}", obj, $"GameObjectPool", Log.PBBoxLoggerName);
                return false;
            }
            RemoveEntryFromLinked(entry);
            bool isUnactiveObjOnReturn = _isUnactiveObjOnReturn;
            if (entry.Handler.NullIfDestroyed() != null)
            {
                isUnactiveObjOnReturn = entry.Handler.IsUnactiveObjOnReturn ?? _isUnactiveObjOnReturn;
                if (entry.Handler is IPoolReturnHandler returnHandler)
                {
                    returnHandler.OnReturnToPool();
                }
            }
            var go = entry.GameObject;
            if (isUnactiveObjOnReturn && go.activeSelf)
            {
                go.SetActive(false);
            }
            go.transform.SetParent(_idleRoot);
            return _pool.Return(entry);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return(PooledGameObject entry)
        {
            return Return(entry.GameObject);
        }

        bool IObjectPool.Return(object obj)
        {
            if (obj is GameObject go)
            {
                return Return(go);
            }
            else if (obj is PooledGameObject entry)
            {
                return Return(entry);
            }
            return false;
        }

        public bool IsActiveItem(GameObject obj) => _activeItems.ContainsKey(obj);

        /// <summary>
        /// 从活动对象列表中移除，并停止对象的活动状态跟踪，对应的entry会被Dispose，需自行管理GameObject的生命周期
        /// </summary>
        public bool RemoveFromActiveList(GameObject obj)
        {
            if (!_activeItems.Remove(obj, out var entry))
            {
                return false;
            }
            RemoveEntryFromLinked(entry);
            entry.DisposeInternal();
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
            ObjectPool.UnregisterAutoClearExpried(this);
            foreach (var kvp in _activeItems)
            {
                if (_IsDestroyActiveItemsOnPoolDispose)
                {
                    DestoryEntry(kvp.Value);
                }
                else
                {
                    kvp.Value.DisposeInternal();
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