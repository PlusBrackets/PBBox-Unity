/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System.Threading;
using PBBox.Attributes.Unity;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{
    /// <summary>
    /// 游戏对象池的来源接口，用于提供对象池的实例
    /// </summary>
    /// <typeparam name="Tkey"></typeparam>
    public interface IGameObjectPoolSource<Tkey>
    {
        IPoolHub<Tkey> GetSource();
    }

    /// <summary>
    /// <para>游戏对象池注册表，用于按生命周期管理Unity游戏对象池</para>
    /// <para>该组件会根据生命周期自动注册和注销游戏对象池，支持异步预创建和引用计数管理</para>
    /// </summary>
    [AddComponentMenu("PBBox/Pooling/GameObject Pool Registry")]
    public class GameObjectPoolRegistry : MonoBehaviour
    {
        [SerializeField, Tooltip("注册的游戏对象池列表, 用于按生命周期管理Unity游戏对象池")]
        private Regsiter[] _registers;
        [SerializeField, Tooltip("是否手动管理对象池的注册与注销")]
        private bool _isManaual = false;
        [SerializeField, Tooltip("是否在OnEnable中注册, OnDisable中注销，否则在Awake/Destroy中注册注销")]
        private bool _registerInOnEnable = false;
        [SerializeField, Tooltip("是否在加载新场景时不销毁该gameObject")]
        private bool _dontDestroyOnLoad = false;
        [SerializeField, Tooltip("对象池空闲对象的根节点")]
        private Transform _idleRoot;
        [Tooltip("对象池的来源，空则取PBBox的IPoolManager.Instance")]
        [SerializeField, SerializeReference, SerializeRefSelector(typeof(IGameObjectPoolSource<object>))]
        private IGameObjectPoolSource<object> _poolSource = null;

        private CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();
        private bool _isRegistered = false;
        private IPoolHub<object> _hub;

        [System.Serializable]
        public struct Regsiter
        {
            public GameObjectPoolDefinition Definition;
            public int PreCreateCount;
            [Tooltip("是否异步预创建对象池中的对象")]
            public bool IsAsyncPreCreate;
            [Tooltip("是否使用prefab作为对象池的标识, 如果为false则使用Definition作为key\n只有定义中使用Prefab时有效")]
            public bool IsPrefabId;
            [Tooltip("是否在注销时尝试释放对象池, 需要引用计数为0\n当使用AssetKey读取prefab时, 释放对象池也可以释放prefab资源的引用, 避免prefab无法卸载")]
            public bool IsDisposeAfterUnregister;
            public Transform IdleRootOverride;

            public bool RegisterTo(IPoolHub<object> hub, GameObjectPoolRegistry registry)
            {
                var key = IsPrefabId && Definition != null && Definition.Prefab != null ? (object)Definition.Prefab : Definition;
                IObjectPool pool = null;
                if (hub.GetPoolReferenceCount(key) < 0)
                {
                    var customFactory = Definition.CustomFactory;
                    pool = customFactory != null ? customFactory.CreatePool(Definition) : new GameObjectPool(Definition);
                    if (!hub.RegisterPool(key, pool))
                    {
                        pool.Dispose();
                        Log.Error($"Failed to register pool with key: {key}", registry, nameof(GameObjectPoolRegistry), Log.PBBoxLoggerName);
                        return false;
                    }
                }
                hub.IncrementPoolReferenceCount(key);
                Transform idleRoot = IdleRootOverride != null ? IdleRootOverride : registry._idleRoot;
                if (idleRoot != null && pool is GameObjectPool _gameObjectPool)
                {
                    _gameObjectPool.SetIdleRoot(idleRoot);
                }
                if (PreCreateCount > 0)
                {
                    if (IsAsyncPreCreate && pool is IAsyncObjectPool asyncPool)
                    {
                        asyncPool.PreCreateAsync(PreCreateCount, registry._cancellationTokenSource.Token).FireAndForget();
                    }
                    else
                    {
                        pool.PreCreate(PreCreateCount);
                    }
                }
                return true;
            }

            public bool UnregisterFrom(IPoolHub<object> hub, GameObjectPoolRegistry registry)
            {
                var key = IsPrefabId && Definition != null && Definition.Prefab != null ? (object)Definition.Prefab : Definition;
                int referenceCount = hub.DecrementPoolReferenceCount(key);
                if (referenceCount == 0)
                {
                    if (IsDisposeAfterUnregister)
                    {
                        if (hub.TryUnregisterAndDisposePool(key))
                        {
                            Log.Info($"Successfully unregistered and disposed pool with key: {key}", registry, nameof(GameObjectPoolRegistry), Log.PBBoxLoggerName);
                        }
                    }
                    return true;
                }
                else if (referenceCount < 0)
                {
                    Log.Error($"Failed to decrement reference count for pool with key: {key}", registry, nameof(GameObjectPoolRegistry), Log.PBBoxLoggerName);
                    return false;
                }
                return true;
            }
        }

        private void Awake()
        {
            if (_dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
            }
            if (!_isManaual && !_registerInOnEnable)
            {
                RegisterAll();
            }
        }

        private void OnEnable()
        {
            if (!_isManaual && _registerInOnEnable)
            {
                RegisterAll();
            }
        }

        private void OnDisable()
        {
            if (!_isManaual && _registerInOnEnable)
            {
                UnregisterAll();
            }
        }

        private void OnDestroy()
        {
            _cancellationTokenSource.Cancel();
            if (!_isManaual && !_registerInOnEnable)
            {
                UnregisterAll();
            }
            _cancellationTokenSource.Dispose();
        }

        private IPoolHub<object> GetTargetHub()
        {
            if (_hub == null)
            {
                _hub = _poolSource?.GetSource() ?? GameObjectPool.Global;
            }
            return _hub;
        }

        private void RegisterAll()
        {
            if (_isRegistered)
            {
                return;
            }
            _isRegistered = true;
            var hub = GetTargetHub();
            if (hub == null || hub.IsDisposed)
            {
                Log.Error($"Failed to get valid target hub", this, nameof(GameObjectPoolRegistry), Log.PBBoxLoggerName);
                return;
            }
            foreach (var register in _registers)
            {
                register.RegisterTo(hub, this);
            }
        }

        private void UnregisterAll()
        {
            if (!_isRegistered)
            {
                return;
            }
            _isRegistered = false;
            var hub = GetTargetHub();
            if (hub == null || hub.IsDisposed)
            {
                Log.Error($"Failed to get valid target hub", this, nameof(GameObjectPoolRegistry), Log.PBBoxLoggerName);
                return;
            }
            foreach (var register in _registers)
            {
                register.UnregisterFrom(hub, this);
            }
        }
    }
}
#endif