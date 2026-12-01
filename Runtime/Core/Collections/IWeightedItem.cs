/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

namespace PBBox.Core.Collections
{
    /// <summary>
    /// 加权项
    /// </summary>
    public interface IWeightedItem
    {
        float Weights { get; set; }
    }

    public interface IWeightedItem<TContent> : IWeightedItem
    {
        TContent Content { get; }
    }
}