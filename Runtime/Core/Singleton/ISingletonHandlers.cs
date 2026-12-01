/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
namespace PBBox.Core.Singletons
{
    /// <summary>
    /// 单例创建处理接口
    /// </summary>
    public interface ISingletonCreateHandler
    {
        /// <summary>
        /// 作为单例创建时调用
        /// </summary>
        void OnCreateAsSingleton();
    }

    /// <summary>
    /// 单例销毁处理接口
    /// </summary>
    public interface ISingletonDestroyHandler
    {
        /// <summary>
        /// 作为单例销毁时调用
        /// </summary>
        void OnDestroyAsSingleton();
    }
}