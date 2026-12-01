/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace PBBox.Core.Singletons.Unity
{
    /// <summary>
    /// 销毁Unity脚本的单例
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class MonoSingletonDestroyerAttribute : CustomSingletonDestroyerAttribute
    {
        public override void DestroyInstance<T>(T instance)
        {
            if (instance != null && instance is Component component)
            {
                if (component != null && component.gameObject != null)
                {
                    GameObject.Destroy(component.gameObject);
                }
            }
        }
    }
}
#endif