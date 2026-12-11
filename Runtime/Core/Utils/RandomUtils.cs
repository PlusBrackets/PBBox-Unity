/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;

namespace PBBox.Core.Utils
{
    public static partial class RandomUtils
    {
        private static System.Random SystemRandom = new System.Random((int)DateTime.Now.Ticks);

        public static int NextRandom => SystemRandom.Next();
        public static double NextRandomDouble => SystemRandom.NextDouble();
        public static float NextRandomFloat => (float)SystemRandom.NextDouble();

        
        /// <summary>
        /// [min,max)
        /// </summary>
        public static float Range(float min, float max)
        {
            return (float)((max - min) * NextRandomFloat + min);
        }

        /// <summary>
        /// [min,max)
        /// </summary>
        public static int Range(int min, int max)
        {
            return SystemRandom.Next(min, max);
        }

        /// <summary>
        /// 根据概率进行抽奖，返回是否中奖
        /// </summary>
        /// <param name="range">概率范围，默认为1</param>
        public static bool Chance(float rate, float range = 1f)
        {
            if (rate >= range)
            {
                return true;
            }
            if (rate <= 0)
            {
                return false;
            }
            return Range(0f, range) < rate;
        }

        /// <summary>
        /// 随机返回true或false，概率各为50%
        /// </summary>
        public static bool Chance()
        {
            return Range(0, 2) == 1;
        }

        #region Array

        /// <summary>
        /// 随机选取数组中的一位
        /// </summary>
        public static T RandomArrayItem<T>(IList<T> array)
        {
            int rIndex = Range(0, array.Count);
            return array[rIndex];
        }

        /// <summary>
        /// 随机取数组中的count位
        /// </summary>
        /// <param name="array"></param>
        /// <param name="count"></param>
        /// <param name="canRepeat"></param>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static T[] RandomArrayItems<T>(IList<T> array, int count, bool canRepeat = true)
        {
            T[] items = new T[Math.Clamp(count, 0, array.Count)];
            if (canRepeat)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    items[i] = RandomArrayItem(array);
                }
            }
            else{
                List<T> _temps = new List<T>(array);
                for(int i = 0;i<items.Length;i++){
                    int rIndex = Range(0,_temps.Count);
                    T temp = _temps[rIndex];
                    _temps.RemoveAt(rIndex);
                    items[i] = temp;
                }
            }
            return items;
        }

        /// <summary>
        /// 打乱array的顺序
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="array"></param>
        /// <param name="startIndex"></param>
        /// <param name="count"></param>
        public static void DisturbArray<T>(T[] array, int startIndex, int count)
        {
            for (int i = 0; i < count - 1; i++)
            {
                int index = startIndex + Range(0, count - 1 - i);
                int exIndex = startIndex + count - 1 - i;
                T temp = array[index];
                array[index] = array[exIndex];
                array[exIndex] = temp;
            }
        }

        /// <summary>
        /// 打乱list的顺序
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="array"></param>
        /// <param name="startIndex"></param>
        /// <param name="count"></param>
        public static void DisturbArray<T>(IList<T> array, int startIndex, int count)
        {
            for (int i = 0; i < count - 1; i++)
            {
                int index = startIndex + Range(0, count - i);
                int exIndex = startIndex + count - 1 - i;
                T temp = array[index];
                array[index] = array[exIndex];
                array[exIndex] = temp;
            }
        }

        /// <summary>
        /// 打乱list的顺序
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="array"></param>
        public static void DisturbArray<T>(IList<T> array)
        {
            DisturbArray(array, 0, array.Count);
        }

        /// <summary>
        /// 打乱array的顺序
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="array"></param>
        public static void DisturbArray<T>(T[] array)
        {
            DisturbArray(array, 0, array.Length);
        }
        #endregion
    }
}