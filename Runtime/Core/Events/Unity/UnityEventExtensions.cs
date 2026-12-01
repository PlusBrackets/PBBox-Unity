/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using UnityEngine.Events;
using System;

namespace PBBox.Core.Events.Unity
{
    [Serializable]
    public class UnityEvent_Object : UnityEvent<object> { }
    [Serializable]
    public class UnityEvent_String : UnityEvent<string> { }
    [Serializable]
    public class UnityEvent_Int : UnityEvent<int> { }
    [Serializable]
    public class UnityEvent_Float : UnityEvent<float> { }
    [Serializable]
    public class UnityEvent_Bool : UnityEvent<bool> { }
}
#endif