/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System.Collections.Generic;

namespace PBBox.Core.Collections
{
    public interface IKeyValueEntry<TKey, TValue>
    {
        TKey Key { get; }
        TValue Value { get; }
        KeyValuePair<TKey, TValue> ToPair();
        void Set(TKey key, TValue value);
    }
}