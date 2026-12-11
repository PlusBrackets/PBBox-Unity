/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PBBox
{
    public static partial class PBMath
    {
        /// <summary>
        /// 求两直线的交点
        /// </summary>
        /// <param name="intersectionPos">相交位置</param>
        /// <param name="isSegments">是否为线段，若true，则只判断线段内的焦点</param>
        public static bool LineIntersection(Vector2 startPos1, Vector2 endPos1, Vector2 startPos2, Vector2 endPos2, out Vector2 intersectionPos, bool isSegments = false)
        {
            intersectionPos = Vector2.zero;
            //判断是否平行

            var d = (endPos1.x - startPos1.x) * (endPos2.y - startPos2.y) - (endPos1.y - startPos1.y) * (endPos2.x - startPos2.x);

            if (d == 0.0f)
            {
                return false;
            }

            var u = ((startPos2.x - startPos1.x) * (endPos2.y - startPos2.y) - (startPos2.y - startPos1.y) * (endPos2.x - startPos2.x)) / d;
            var v = ((startPos2.x - startPos1.x) * (endPos1.y - startPos1.y) - (startPos2.y - startPos1.y) * (endPos1.x - startPos1.x)) / d;

            if (isSegments && (u < 0.0f || u > 1.0f || v < 0.0f || v > 1.0f))
            {
                return false;
            }

            intersectionPos.x = startPos1.x + u * (endPos1.x - startPos1.x);
            intersectionPos.y = startPos1.y + u * (endPos1.y - startPos1.y);

            return true;
        }

        //? Vector已重载==，用于近似相等
        //        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        //        public static bool IsAlmostEqual(this Vector2 a, Vector2 b, float deviation = 0.00001f)//float.Epsilon)
        //        {
        //            return a.x.IsAlmostEqual(b.x, deviation) && a.y.IsAlmostEqual(b.y, deviation);
        //        }

        /// <summary>
        /// 四舍五入到multiple的最近倍数。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2 RoundToNearestMultiple(Vector2 v, float multipleX, float multipleY)
        {
            v.x = multipleX == 0f ? 0 : Mathf.RoundToInt(v.x / multipleX) * multipleX;
            v.y = multipleY == 0f ? 0 : Mathf.RoundToInt(v.y / multipleY) * multipleY;
            return v;
        }

        /// <summary>
        /// 四舍五入到multiple的最近倍数。
        /// </summary>
        public static Vector2 RoundToNearestMultiple(Vector2 v, float multiple)
        {
            return RoundToNearestMultiple(v, multiple, multiple);
        }

        /// <summary>
        /// 四舍五入到multiple的最近倍数。
        /// </summary>
        public static Vector2 RoundToNearestMultiple(Vector2 v, Vector2 multiple)
        {
            return RoundToNearestMultiple(v, multiple.x, multiple.y);
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 RoundToNearestMultiple(Vector3 v, float multipleX, float multipleY, float multipleZ)
        {
            v.x = multipleX == 0f ? 0 : Mathf.RoundToInt(v.x / multipleX) * multipleX;
            v.y = multipleY == 0f ? 0 : Mathf.RoundToInt(v.y / multipleY) * multipleY;
            v.z = multipleZ == 0f ? 0 : Mathf.RoundToInt(v.z / multipleZ) * multipleZ;
            return v;
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        public static Vector3 RoundToNearestMultiple(Vector3 v, float multiple)
        {
            return RoundToNearestMultiple(v, multiple, multiple, multiple);
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        public static Vector3 RoundToNearestMultiple(Vector3 v, Vector3 multiple)
        {
            return RoundToNearestMultiple(v, multiple.x, multiple.y, multiple.z);
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector4 RoundToNearestMultiple(Vector4 v, float multipleX, float multipleY, float multipleZ, float multipleW)
        {
            v.x = multipleX == 0f ? 0 : Mathf.RoundToInt(v.x / multipleX) * multipleX;
            v.y = multipleY == 0f ? 0 : Mathf.RoundToInt(v.y / multipleY) * multipleY;
            v.z = multipleZ == 0f ? 0 : Mathf.RoundToInt(v.z / multipleZ) * multipleZ;
            v.w = multipleW == 0f ? 0 : Mathf.RoundToInt(v.w / multipleW) * multipleW;
            return v;
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        public static Vector4 RoundToNearestMultiple(Vector4 v, float multiple)
        {
            return RoundToNearestMultiple(v, multiple, multiple, multiple, multiple);
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        public static Vector4 RoundToNearestMultiple(Vector4 v, Vector4 multiple)
        {
            return RoundToNearestMultiple(v, multiple.x, multiple.y, multiple.z, multiple.w);
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Rect RoundToNearestMultiple(Rect rect, float multipleX, float multipleY, float multipleW, float multipleH)
        {
            Vector2 vp = RoundToNearestMultiple(rect.position, multipleX, multipleY);
            Vector2 vs = RoundToNearestMultiple(rect.size, multipleW, multipleH);

            rect.position = vp;
            rect.size = vs;

            return rect;
        }

        /// <summary>
        /// 四舍五入到multiple的最近整数倍。
        /// </summary>
        public static Rect RoundToNearestMultiple(Rect rect, float multiple)
        {
            return RoundToNearestMultiple(rect, multiple, multiple, multiple, multiple);
        }

    }
}
#endif