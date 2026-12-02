/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PBBox.Core.AssetManagement
{
    [System.Serializable]
    public struct AssetKey
    {
#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField]
#endif
        private string _key;
#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField]
#endif
        private AssetLoadType _loadType;

        public string Key => _key;
        /// <summary>
        /// 加载方式
        /// </summary>
        public int LoadTypeId => (int)_loadType;
        /// <summary>
        /// 加载方式
        /// </summary>
        public AssetLoadType LoadType => _loadType;

        public AssetKey(string key, AssetLoadType loadType)
        {
            _key = key;
            _loadType = loadType;
        }

        public AssetKey(string key, int loadTypeId)
        {
            _key = key;
            _loadType = (AssetLoadType)loadTypeId;
        }

        public AssetKey(string key)
        {
            _key = key;
            _loadType = AssetLoadType.Default;
        }
    }
}