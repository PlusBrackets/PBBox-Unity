/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
namespace PBBox.Core.Pooling.Unity
{
    /// <summary>
    /// 表示可被对象池管理的GameObject的处理器接口，可再继承IPoolHolder, IPoolOnRentHandle, IPoolOnReturnHandle接口接受对象池的管理的回调
    /// </summary>
    public interface IPooledGameObjectHandler
    {
        /// <summary>
        /// 是否在租用时激活对象，覆盖对象池默认设置
        /// </summary>
        bool? IsActiveObjOnRentOverride { get; }
        /// <summary>
        /// 是否在归还时取消激活对象，覆盖对象池默认设置
        /// </summary>
        bool? IsUnactiveObjOnReturn { get; }
        void OnCreateAsPoolable();
    }
}