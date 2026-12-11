/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

using System;
using System.Runtime.CompilerServices;

namespace PBBox
{
    public static partial class PBMath
    {
        /// <summary>
        /// 检查两个数的差是否小于给定的epsilon值
        /// </summary>
        public static bool ApproximatelyEqualAbs(float a, float b, float epsilon = 1e-5f)
        {
            return MathF.Abs(a - b) <= epsilon;
        }

        /// <summary>
        /// 检查两个数的相对差是否小于给定的相对epsilon值，适用于数值有可能较大(精度降低)的情况
        /// </summary>
        public static bool ApproximatelyEqualRel(float a, float b, float relativeEpsilon = 1e-5f)
        {
            return MathF.Abs(a - b) <= relativeEpsilon * MathF.Max(MathF.Abs(a), MathF.Abs(b));
        }

        /// <summary>
        /// 四舍五入到multiple的最近倍数。
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float RoundToNearestMultiple(float value, float multiple)
        {
            if (multiple == 0)
            {
                return 0;
            }
            return MathF.Round(value / multiple, MidpointRounding.AwayFromZero) * multiple;
        }

        /// <summary>
        /// 将值从源范围映射到目标范围。
        /// </summary>
        public static float Remap(this float value, float srcMin, float srcMax, float dstMin, float dstMax)
        {
            return (value - srcMin) / (srcMax - srcMin) * (dstMax - dstMin) + dstMin;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float RemapClamp(this float value, float srcMin, float srcMax, float dstMin, float dstMax)
        {
            float v = (value - srcMin) / (srcMax - srcMin) * (dstMax - dstMin) + dstMin;
            return Math.Clamp(v, dstMin, dstMax);
        }

        /// <summary>
        /// 是否在循环范围内，如一天24小时，6点是否在20点到8点之间
        /// </summary>
        /// <param name="length">循环长度，如一天24小时</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsInCycleRange(float value, float left, float right, float length)
        {
            if (left > right)
            {
                right += length;
                if (value < left)
                {
                    value += length;
                }
            }
            if (value > left && value <= right)
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// 将角度规范化到0-360度范围内。unity可用Mathf.Repeat代替
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float NormalizeAngle(float degree)
        {
            degree %= 360f;
            if (degree < 0)
            {
                degree += 360f;
            }
            if(degree >= 360f)
            {
                //float临界兜底
                degree -= 360f;
            }
            return degree;
        }

        /// <summary>
        /// 相加不溢出，溢出时返回int.MaxValue或int.MinValue
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int AddSafe(this int a, int b)
        {
            if (b > 0 && a > int.MaxValue - b)
            {
                return int.MaxValue;
            }
            else if (b < 0 && a < int.MinValue - b)
            {
                return int.MinValue;
            }
            else
            {
                return a + b;
            }
        }

        /// <summary>
        /// 相减不溢出，溢出时返回int.MaxValue或int.MinValue
        /// </summary>
        public static int SubtractSafe(this int a, int b)
        {
            return AddSafe(a, -b);
        }

        /// <summary>
        /// 相加不溢出，溢出时返回long.MaxValue或long.MinValue
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long AddSafe(this long a, long b)
        {
            if (b > 0 && a > long.MaxValue - b)
            {
                return long.MaxValue;
            }
            else if (b < 0 && a < long.MinValue - b)
            {
                return long.MinValue;
            }
            else
            {
                return a + b;
            }
        }

        /// <summary>
        /// 相减不溢出，溢出时返回long.MaxValue或long.MinValue
        /// </summary>
        public static long SubtractSafe(this long a, long b)
        {
            return AddSafe(a, -b);
        }

        /// <summary>
        /// 转换为int，溢出时返回int.MaxValue或int.MinValue
        /// </summary>
        public static int ClampToInt(this long value)
        {
            return (int)Math.Clamp(value, int.MinValue, int.MaxValue);
        }
    }
}