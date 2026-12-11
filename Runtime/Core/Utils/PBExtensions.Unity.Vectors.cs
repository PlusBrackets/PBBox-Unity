/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PBBox
{
    public static partial class PBExtensions
    {
        /// <summary>
        /// 将Vector2的XY分量转化为Vector3的XZ分量
        /// </summary>
        public static Vector3 ToVector3XZ(this Vector2 v2, float y = 0f)
        {
            return new Vector3(v2.x, y, v2.y);
        }

        /// <summary>
        /// 将Vector2的XY分量转化为Vector3的XZ分量
        /// </summary>
        /// <param name="v2"></param>
        public static Vector3Int ToVector3XZ(this Vector2Int v2, int y = 0)
        {
            return new Vector3Int(v2.x, y, v2.y);
        }

        /// <summary>
        /// 将Vector3的XZ分量转化为Vector2的XY分量
        /// </summary>
        public static Vector2 ToVector2XZ(this Vector3 v3)
        {
            return new Vector2(v3.x, v3.z);
        }

        /// <summary>
        /// 将Vector3的XZ分量转化为Vector2的XY分量
        /// </summary>
        public static Vector2Int ToVector2XZ(this Vector3Int v3)
        {
            return new Vector2Int(v3.x, v3.z);
        }

        /// <summary>
        /// 判断两个Vector是否在指定的平方容差范围内接近，内部用sqrMagnitude进行比较
        /// </summary>
        public static bool IsCloeseTo(this Vector2 a, Vector2 b, float sqrTolerance = 0.00001f)//float.Epsilon)
        {
            return (a - b).sqrMagnitude <= sqrTolerance;
        }

        /// <summary>
        /// 判断两个Vector是否在指定的平方容差范围内接近，内部用sqrMagnitude进行比较
        /// </summary>
        public static bool IsCloeseTo(this Vector3 a, Vector3 b, float sqrTolerance = 0.00001f)//float.Epsilon)
        {
            return (a - b).sqrMagnitude <= sqrTolerance;
        }

        /// <summary>
        /// 判断两个Vector是否在指定的平方容差范围内接近，内部用sqrMagnitude进行比较
        /// </summary>
        public static bool IsCloeseTo(this Vector4 a, Vector4 b, float srqTolerance = 0.00001f)//float.Epsilon)
        {
            return (a - b).sqrMagnitude <= srqTolerance;
        }

        /// <summary>
        /// 计算路径点数组的总路程
        /// </summary>
        /// <param name="isClosed">首尾是否闭合</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float PathLength(this IReadOnlyList<Vector3> points, bool isClosed = false)
        {
            int count = points.Count;
            if (count < 2)
            {
                return 0;
            }
            float pathLength = .0f;
            var prev = points[0];
            for (int i = 1; i < points.Count; i++)
            {
                var cur = points[i];
                pathLength += Vector3.Distance(prev, cur);
                prev = cur;
            }
            if (isClosed)
            {
                pathLength += Vector3.Distance(prev, points[0]);
            }
            return pathLength;
        }

        /// <summary>
        /// 计算路径点数组的总路程
        /// </summary>
        /// <param name="isClosed">首尾是否闭合</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float PathLength(this IReadOnlyList<Vector2> points, bool isClosed = false)
        {
            int count = points.Count;
            if(count < 2)
            {
                return 0;
            }
            float pathLength = .0f;
            var prev = points[0];
            for (int i = 1; i < points.Count; i++)
            {
                var cur = points[i];
                pathLength += Vector3.Distance(prev, cur);
                prev = cur;
            }
            if (isClosed)
            {
                pathLength += Vector3.Distance(prev, points[0]);
            }
            return pathLength;
        }
        
    }
}
#endif