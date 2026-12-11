/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PBBox.Attributes.Unity
{
    /// <summary>
    /// 将int类型绘制为单选的Layer
    /// </summary>
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public sealed class SingleLayerMaskAttribute : PropertyAttribute
    {
        public SingleLayerMaskAttribute() { }

#if UNITY_EDITOR

        [CustomPropertyDrawer(typeof(SingleLayerMaskAttribute))]
        public class Drawer : PropertyDrawer
        {
            public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
            {
                SingleLayerMaskAttribute _attribute = (SingleLayerMaskAttribute)attribute;
                GUIContent _lable = new GUIContent(label);
                property.intValue = EditorGUI.LayerField(position, _lable, property.intValue);
            }
        }
#endif
    }
}
#endif