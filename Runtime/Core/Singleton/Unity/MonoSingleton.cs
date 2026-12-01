/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace PBBox.Core.Singletons.Unity
{
    /// <summary>
    /// Unity脚本单例基类，需要搭配MonoSingletonCreatorAttribute和MonoSingletonDestroyAttribute使用
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public abstract class MonoSingleton<T> : MonoBehaviour, ISingleton<T> where T : MonoSingleton<T>
    {
        public static T Instance => ISingleton<T>.Instance;
        public static T InstanceRaw => ISingleton<T>.InstanceRaw;
        public static bool HasInstance() => ISingleton<T>.HasInstance();
        public static void Create() => ISingleton<T>.Create();
        public static void Destroy() => ISingleton<T>.Destroy();
        public static void SetInstance(T newInstance) => ISingleton<T>.SetInstance(newInstance);

        protected virtual void OnDestroy()
        {
            if(ISingleton<T>.InstanceRaw == this)
            {
                ISingleton<T>.Destroy();
            }
        }
    }
}
#endif