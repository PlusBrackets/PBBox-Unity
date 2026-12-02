/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace PBBox
{
    /// <summary>
    /// 比较对象引用是否相等的比较器
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public sealed class ReferenceComparer<T> : IEqualityComparer<T> where T: class
    {
        public static readonly ReferenceComparer<T> Instance = new ReferenceComparer<T>();

        public bool Equals(T x, T y) => ReferenceEquals(x, y);

        public int GetHashCode(T obj) =>
            ReferenceEquals(obj, null) ? 0 : RuntimeHelpers.GetHashCode(obj);
    }
}