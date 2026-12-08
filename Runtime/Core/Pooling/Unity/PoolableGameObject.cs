/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using PBBox.Core.AssetManagement;
using PBBox.Core.Pooling;
using PBBox.Core.Pooling.Unity;
using UnityEngine;

[CreateAssetMenu(fileName = "GameObject Pool Definition", menuName = "PBBox/GameObject Pool Definition")]
public class GameObjectPoolDefinition : ScriptableObject
{
    [SerializeField]
    private GameObject _prefab;
    [SerializeField]
    private AssetKey _assetKey;

    [SerializeField]
    private GameObjectPoolParams _poolParams = GameObjectPoolParams.Default;

    public GameObject Prefab => _prefab;
    public AssetKey AssetKey => _assetKey;
    public GameObjectPoolParams PoolParams => _poolParams;
}
 #endif