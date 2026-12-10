/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using PBBox.Core.Attributes.Unity;
using PBBox.Core.AssetManagement;
using UnityEngine;

namespace PBBox.Core.Pooling.Unity
{
    using ICustomFactory = IObjectPoolFactory<PooledGameObject, GameObjectPoolDefinition>;

    [CreateAssetMenu(fileName = "GameObject Pool Definition", menuName = "PBBox/GameObject Pool Definition")]
    public class GameObjectPoolDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("使用预制体作为对象池的模板，优先使用预制体，设置为空时使用资源键")]
        private GameObject _prefab;
        [SerializeField, Tooltip("使用资源键作为对象池的模板")]
        private AssetKey _assetKey;
        [Space, SerializeField]
        private GameObjectPoolParams _poolParams = GameObjectPoolParams.Default;
        [Space, SerializeReference, SerializeRefSelector(typeof(ICustomFactory)), Tooltip("自定义对象池工厂，设置为空使用默认的创建方式")]
        private ICustomFactory _customFactory;


        public GameObject Prefab => _prefab;
        public AssetKey AssetKey => _assetKey;
        public GameObjectPoolParams PoolParams => _poolParams;
        public ICustomFactory CustomFactory => _customFactory;

    }
}
 #endif