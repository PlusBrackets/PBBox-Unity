/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
namespace PBBox.Core.Timing
{
    public enum UpdateTiming
    {
        GameUpdate,
        LateUpdate,
#if UNITY_5_3_OR_NEWER
        FixedUpdate,
#endif
    }
}