/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Singletons
{
    /// <summary>
    /// 自定义单例的创建
    /// </summary>
    public abstract class CustomSingletonCreatorAttribute : Attribute
    {
        public abstract T CreateInstance<T>(Type instanceType) where T : class;
    }

}