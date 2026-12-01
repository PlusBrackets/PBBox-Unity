/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Singletons
{
    /// <summary>
    /// 自定义单例的销毁
    /// </summary>
    public abstract class CustomSingletonDestroyerAttribute : Attribute
    {
        public abstract void DestroyInstance<T>(T instance);
    }
}