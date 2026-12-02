/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PBBox.Core.AssetManagement
{
    /// <summary>
    /// 资源加载类型
    /// </summary>
    public enum AssetLoadType
    {
        /// <summary>
        /// 使用默认的资源加载类型，可在PBBoxSettings.AssetLoaderDefaultId中设置。
        /// <para>默认使用Resources加载器</para>
        /// </summary>
        Default = 0,
#if UNITY_5_3_OR_NEWER
        /// <summary>
        /// Unity从Resources文件夹加载资源
        /// </summary>
        Resources = 1,
        Addressable = 2,
        //AssetBundle = 3,
#endif
    }
}