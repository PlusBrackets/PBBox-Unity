/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Playables;

namespace PBBox
{
    public static partial class PBExtensions
    {
        /// <summary>
        /// 先停止coroutine已有协程，再启动新的协程并赋值给coroutine
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void StartCoroutine(this MonoBehaviour handler, ref Coroutine coroutine, IEnumerator routine)
        {
            handler.StopCoroutine(ref coroutine);
            coroutine = handler.StartCoroutine(routine);
        }

        /// <summary>
        /// 停止coroutine协程并将其置为null
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void StopCoroutine(this MonoBehaviour handler, ref Coroutine coroutine)
        {
            if (coroutine == null)
            {
                return;
            }
            handler.StopCoroutine(coroutine);
            coroutine = null;
        }

        /// <summary>
        /// 安全地处理可以被销毁的Unity对象，如果对象被销毁会返回空
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T NullIfDestroyed<T>(this T obj) where T : class
        {
            if (obj == null)
            {
                return null;
            }
            if (obj is UnityEngine.Object unityObj && unityObj == null)
            {
                return null;
            }
            return obj;
        }


        public static T GetOrAddComponent<T>(this Component component) where T : Component
        {
            return component.gameObject.GetOrAddComponent<T>();
        }

        /// <summary>
        /// 如果组件是指定类型则直接返回，否则尝试获取该类型的组件
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T ParseOrGetComponent<T>(this Component component)
        {
            if (component is T typedComp)
            {
                return typedComp;
            }
            else
            {
                return component.GetComponent<T>();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            if (component == null)
            {
                component = gameObject.AddComponent<T>();
            }
            return component;
        }

        /// <summary>
        /// 递归遍历Transform的所有子对象并执行指定的操作，深度优先，先序
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ForeachChildren(this Transform parent, System.Action<Transform> action, int maxDepth = int.MaxValue, int currentDepth = 0)
        {
            if (currentDepth >= maxDepth)
            {
                return;
            }
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                action(child);
                ForeachChildren(child, action, maxDepth, currentDepth + 1); // 深度优先，先序
            }
        }

        /// <summary>
        /// 递归遍历所有子对象并查找第一个满足条件的Transform，
        /// 先检查当前层的子对象，再递归检查更深层的子对象
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Transform SearchChildern(this Transform parent, System.Predicate<Transform> match, int maxDepth = int.MaxValue, int currentDepth = 0)
        {
            if (currentDepth >= maxDepth)
            {
                return null;
            }
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (match(child))
                {
                    return child;
                }
            }
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                Transform _result = SearchChildern(child, match, maxDepth, currentDepth + 1);
                if (_result != null)
                {
                    return _result;
                }
            }
            return null;
        }
        
        /// <summary>
        /// 获得总时间 lastKeyTime - firstKeyTime
        /// </summary>
        public static float GetDuration(this AnimationCurve target)
        {
            if (target.length >= 2)
            {
                return target[target.length - 1].time - target[0].time;
            }
            return 0;
        }

        /// <summary>
        /// 按比例进度evaluate
        /// </summary>
        /// <param name="totalProgress">与该curve宽度对应的宽度</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Evaluate(this AnimationCurve target, float progress, float totalProgress)
        {
            float w = target.GetDuration();
            if (w > 0 && totalProgress > 0)
            {
                progress = progress / totalProgress * w;
            }
            return target.Evaluate(progress);
        }

        /// <summary>
        /// 设置PlayableDirector的通用绑定
        /// </summary>
        public static void SetGenericBinding(this PlayableDirector director, string bindingStreamName, Object value)
        {
            if (director.playableAsset == null)
            {
                Log.Error($"PlayableDirector {director.name} has no playableAsset, please use SetGenericBinding(Object, Object) instead.");
                return;
            }
            Object _sourceObj = director.playableAsset.outputs.FirstOrDefault(x => x.streamName == bindingStreamName).sourceObject;
            if (_sourceObj == null)
            {
                Log.Error($"PlayableDirector {director.name} has no output named {bindingStreamName}");
                return;
            }
            director.SetGenericBinding(_sourceObj, value);
        }

        /// <summary>
        /// 获取PlayableDirector的通用绑定
        /// </summary>
        public static Object GetGenericBinding(this PlayableDirector director, string bindingStreamName)
        {
            if (director.playableAsset == null)
            {
                Log.Error($"PlayableDirector {director.name} has no playableAsset, please use GetGenericBinding(Object) instead.");
                return null;
            }
            Object _sourceObj = director.playableAsset.outputs.FirstOrDefault(x => x.streamName == bindingStreamName).sourceObject;
            if (_sourceObj == null)
            {
                return null;
            }
            return director.GetGenericBinding(_sourceObj);
        }
    }
}
#endif