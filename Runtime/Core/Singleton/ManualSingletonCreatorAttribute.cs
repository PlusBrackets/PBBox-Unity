/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Singletons
{
    /// <summary>
    /// 手动创建单例，该特性会使单例类无法自动创建，需要手动使用SetInstance来设置实例
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class ManualSingletonCreatorAttribute : CustomSingletonCreatorAttribute
    {
        public override T CreateInstance<T>(Type instanceType)
        {
            Log.Error(
                $"This singleton must be set manually, please use Singleton<{typeof(T).Name}>.SetInstance()",
                typeof(T).Name,
                Log.PBBoxLoggerName
                );
            return null;
        }
    }
}