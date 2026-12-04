/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PBBox.Core.AssetManagement
{
    [System.Serializable]
    public partial struct AssetKey: System.IEquatable<AssetKey>
    {
#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField]
#endif
        private string _path;
#if UNITY_5_3_OR_NEWER
        [UnityEngine.SerializeField]
#endif
        private AssetLoadType _loadType;

        public string Path => _path;
        /// <summary>
        /// 加载方式
        /// </summary>
        public int LoadTypeId => (int)_loadType;
        /// <summary>
        /// 加载方式
        /// </summary>
        public AssetLoadType LoadType => _loadType;
        public bool IsValid => !string.IsNullOrEmpty(_path);

        public AssetKey(string key, AssetLoadType loadType)
        {
            _path = key;
            _loadType = loadType;
        }

        public AssetKey(string key, int loadTypeId)
        {
            _path = key;
            _loadType = (AssetLoadType)loadTypeId;
        }

        public AssetKey(string key)
        {
            _path = key;
            _loadType = AssetLoadType.Default;
        }

        public override string ToString()
        {
            return $"({_loadType}):{_path}";
        }

        public bool Equals(AssetKey other)
        {
            return _path == other._path && _loadType == other._loadType;
        }

        public override bool Equals(object obj)
        {
            return obj is AssetKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_path, _loadType);
        }

        public static bool operator ==(AssetKey a, AssetKey b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(AssetKey a, AssetKey b)
        {
            return !a.Equals(b);
        }

    }
}