///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//#if UNITY_5_3_OR_NEWER
//using System.Collections.Generic;
//using System.Collections;
//using UnityEngine;
//using System.Runtime.CompilerServices;
//
//namespace PBBox.Core.AssetManagement
//{
//    public abstract partial class AssetLoaderBase
//    {
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        protected bool IsAssetVaildUnity()
//        {
//            if (_asset is Object unityObject)
//            {
//                return unityObject != null;
//            }
//            return true;
//        }
//
//        protected IList<TObject> ConvertToList<TObject>(IEnumerable array)
//        {
//            if (array == null)
//            {
//                return new List<TObject>();
//            }
//            var list = new List<TObject>();
//            foreach (var item in array)
//            {
//                if (item is TObject asset)
//                {
//                    list.Add(asset);
//                }
//            }
//            return list;
//        }
//    }
//}
//#endif