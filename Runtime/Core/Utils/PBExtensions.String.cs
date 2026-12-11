/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace PBBox
{
    public static partial class PBExtensions
    {
        /// <summary>
        /// 从字符串中获取稳定HashCode
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetStableHashCode(this string str)
        {
            if (string.IsNullOrEmpty(str))
            {
                return 0;
            }

            unchecked
            {
                int hash = 23;
                foreach (char c in str)
                {
                    hash = hash * 31 + c;
                }
                return hash;
            }
        }
        
        /// <summary>
        /// 转为float，不成功则返回默认值
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float ToFloat(this string str, float defaultValue = 0)
        {
            if (!float.TryParse(str, out float value))
            {
                value = defaultValue;
            }
            return value;
        }

        /// <summary>
        /// 转化为int，不成功则返回默认值
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ToInt(this string str, int defaultValue = 0)
        {
            if (!int.TryParse(str, out int value))
            {
                value = defaultValue;
            }
            return value;
        }

        /// <summary>
        /// 转为double，不成功则返回默认值
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double ToDouble(this string str, double defaultValue = 0)
        {
            if (!double.TryParse(str, out double value))
            {
                value = defaultValue;
            }
            return value;
        }

        /// <summary>
        /// 转为long，不成功则返回默认值
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long ToLong(this string str, long defaultValue = 0)
        {
            if (!long.TryParse(str, out long value))
            {
                value = defaultValue;
            }
            return value;
        }


        /// <summary>
        /// string是否包含给定的多个string中的其中一个
        /// </summary>
        public static bool Contains<T>(this string target, T values, StringComparison comparison = StringComparison.Ordinal) where T : IEnumerable<string>
        {
            foreach (string str in values)
            {
                if (target.Contains(str, comparison))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// string是否包含给定的多个string中的其中一个
        /// </summary>
        public static bool Contains(this string target, string[] values, StringComparison comparison = StringComparison.Ordinal)
        {
            foreach (string str in values)
            {
                if (target.Contains(str, comparison))
                {
                    return true;
                }
            }
            return false;
        }
    }
}