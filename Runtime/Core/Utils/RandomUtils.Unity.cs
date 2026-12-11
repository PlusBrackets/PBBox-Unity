/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace PBBox.Core.Utils
{
    public static partial class RandomUtils
    {
        /// <summary>
        /// 在单位圆里随机
        /// </summary>
        public static Vector2 InsideUnitCircle
        {
            get
            {
                double r = NextRandomDouble;
                float r2 = Mathf.Sqrt((float)r);
                return OnsideUnitCircle * r2;
            }
        }

        /// <summary>
        /// 在单位圆上随机
        /// </summary>
        public static Vector2 OnsideUnitCircle
        {
            get
            {
                double t = NextRandomDouble * 2 * Mathf.PI;
                return new Vector2(Mathf.Sin((float)t), Mathf.Cos((float)t));
            }
        }
        
        /// <summary>
        /// [x,y]
        /// </summary>    
        public static int RandomRange(this Vector2Int target)
        {
            return Range(target.x, target.y + 1);
        }

        /// <summary>
        /// [x,y]
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static float RandomRange(this Vector2 target)
        {
            return Range(target.x, target.y);
        }

        /// <summary>
        /// rect里的随机点
        /// </summary>
        public static Vector2 RandomInsidePoint(this Rect target)
        {
            return new Vector2(
                Range(target.xMin, target.xMax),
                Range(target.yMin, target.yMax)
            );
        }
    }
}
#endif