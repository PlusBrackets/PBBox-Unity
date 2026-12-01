/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System.Linq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace PBBox.Core.Utils
{
    /// <summary>
    /// c#反射工具
    /// </summary>
    public static class ReflectionUtils
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static IReadOnlyCollection<Assembly> GetCurrentAssemblies()
        {
#if UNITY_5_3_OR_NEWER
            return UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();

#else
            return AppDomain.CurrentDomain.GetAssemblies();
#endif
        }

        /// <summary>
        /// 获取T的所有子类
        /// </summary>
        /// <param name="moreDeep"></param>
        /// <param name="containAbstract">是否包括抽象类</param>
        /// <param name="domain"></param>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static IEnumerable<Type> GetAllChildClass<T>(bool moreDeep = true, bool containAbstract = false, IEnumerable<string> assemblyNames = null)
        {
            return GetAllChildClass(typeof(T), moreDeep, containAbstract, assemblyNames);
        }

        /// <summary>
        /// 获取target的所有子类
        /// </summary>
        /// <param name="target"></param>
        /// <param name="moreDeep"></param>
        /// <param name="containAbstract"></param>
        /// <param name="domain"></param>
        /// <returns></returns>
        public static IEnumerable<Type> GetAllChildClass(this Type target, bool moreDeep = true, bool containAbstract = false, IEnumerable<string> assemblyNames = null)
        {
#if PB_TEST_LOG || UNITY_EDITOR
            var test = new System.Diagnostics.Stopwatch();
            test.Start();
#endif
            Type type = target;
            IEnumerable<Type> result = null;
            if (moreDeep)
            {
                if (type.IsClass)
                    result = GetCurrentAssemblies().Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                        .SelectMany(a => a.GetTypes().Where(t => (containAbstract || !t.IsAbstract) && t.IsSubclassOf(type)));
                else if (type.IsInterface)
                    result = GetCurrentAssemblies().Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                        .SelectMany(a => a.GetTypes().Where(t => (containAbstract || !t.IsAbstract) && type.IsAssignableFrom(t)));
            }
            else
            {
                if (type.IsClass)
                    result = GetCurrentAssemblies().Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                        .SelectMany(a => a.GetTypes().Where(t => (containAbstract || !t.IsAbstract) && t.BaseType == type));
                else if (type.IsInterface)
                    result = GetCurrentAssemblies().Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                        .SelectMany(a => a.GetTypes().Where(t => (containAbstract || !t.IsAbstract) && t.GetInterfaces().Contains(type)));
            }
#if PB_TEST_LOG || UNITY_EDITOR

            test.Stop();
            Log.Debug($"反射获取{target}的子类(count:{result.Count()}),用时:{test.Elapsed.TotalMilliseconds}ms", loggerName: Log.PBBoxLoggerName);
#endif
            return result;
        }

        /// <summary>
        /// 获取所有带有给定Attribute的类
        /// </summary>
        /// <param name="containAbstract"></param>
        /// <param name="inherit"></param>
        /// <param name="domain"></param>
        /// <typeparam name="TAttribute"></typeparam>
        /// <returns></returns>
        public static IEnumerable<Type> GetAllClassWithAttribute<TAttribute>(bool containAbstract = false, bool inherit = true, IEnumerable<string> assemblyNames = null) where TAttribute : Attribute
        {
#if PB_TEST_LOG || UNITY_EDITOR
            var test = new System.Diagnostics.Stopwatch();
            test.Start();
#endif
            var result = GetCurrentAssemblies().Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                .SelectMany(a => a.GetTypes().Where(t => t.IsDefined(typeof(TAttribute), inherit)));
#if PB_TEST_LOG || UNITY_EDITOR
            test.Stop();
            Log.Debug($"反射获取带有{typeof(TAttribute)}特性的类型(count:{result.Count()}),用时:{test.Elapsed.TotalMilliseconds}ms", loggerName: Log.PBBoxLoggerName);
#endif
            return result;
        }

        /// <summary>
        /// 获得所有带有给定Attribute的子类
        /// </summary>
        /// <param name="target"></param>
        /// <param name="inherit"></param>
        /// <param name="moreDeep"></param>
        /// <param name="containAbstract"></param>
        /// <param name="domain"></param>
        /// <typeparam name="TAttribute"></typeparam>
        /// <returns></returns>
        public static IEnumerable<Type> GetAllChildClassWithAttribute<TAttribute>(this Type target, bool inherit = false, bool moreDeep = true, bool containAbstract = false, IEnumerable<string> assemblyNames = null) where TAttribute : Attribute
        {
            return GetAllChildClass(target, moreDeep, containAbstract, assemblyNames).Where(t => t.IsDefined(typeof(TAttribute), inherit));
        }

        /// <summary>
        /// 获得所有带有给定Attribute的子类
        /// </summary>
        /// <param name="inherit"></param>
        /// <param name="moreDeep"></param>
        /// <param name="containAbstract"></param>
        /// <param name="domain"></param>
        /// <typeparam name="TType"></typeparam>
        /// <typeparam name="TAttribute"></typeparam>
        /// <returns></returns>
        public static IEnumerable<Type> GetAllChildClassWithAttribute<TType, TAttribute>(bool inherit = false, bool moreDeep = true, bool containAbstract = false, IEnumerable<string> assemblyNames = null) where TAttribute : Attribute
        {
            return GetAllChildClassWithAttribute<TAttribute>(typeof(TType), inherit, moreDeep, containAbstract, assemblyNames);
        }

        /// <summary>
        /// 获取所有带有给定Attribute的方法
        /// </summary>
        /// <param name="inherit"></param>
        /// <param name="domain"></param>
        /// <typeparam name="TAttribute"></typeparam>
        /// <returns></returns>
        public static IEnumerable<MethodInfo> GetAllMethodWithAtturbute<TAttribute>(BindingFlags bindingFlags = BindingFlags.Default, bool inherit = false, IEnumerable<string> assemblyNames = null)
        {
#if PB_TEST_LOG || UNITY_EDITOR
            var test = new System.Diagnostics.Stopwatch();
            test.Start();
#endif
            IEnumerable<MethodInfo> result = null;

            result = GetCurrentAssemblies().Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                .SelectMany(a => a.GetTypes().SelectMany(t => t.GetMethods(bindingFlags).Where(m => m.IsDefined(typeof(TAttribute), inherit))));
#if PB_TEST_LOG || UNITY_EDITOR
            test.Stop();
            Log.Debug($"反射获取带有{typeof(TAttribute)}特性的方法(count:{result.Count()}),用时:{test.Elapsed.TotalMilliseconds}ms", loggerName: Log.PBBoxLoggerName);
#endif
            return result;
        }

        /// <summary>
        /// 获取所有带有给定Attribute的方法
        /// </summary>
        /// <param name="inherit"></param>
        /// <param name="domain"></param>
        /// <typeparam name="TMethodAttribute"></typeparam>
        /// <returns></returns>
        public static IEnumerable<MethodInfo> GetAllMethodWithAtturbute<TClassAttribute, TMethodAttribute>(BindingFlags bindingFlags = BindingFlags.Default, bool inherit = false, IEnumerable<string> assemblyNames = null)
        {
#if PB_TEST_LOG || UNITY_EDITOR
            var test = new System.Diagnostics.Stopwatch();
            test.Start();
#endif
            IEnumerable<MethodInfo> result = null;

            result = GetCurrentAssemblies().Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                .SelectMany(a => a.GetTypes().Where(t => t.IsDefined(typeof(TClassAttribute), inherit)).SelectMany(t => t.GetMethods(bindingFlags).Where(m => m.IsDefined(typeof(TMethodAttribute), inherit))));
#if PB_TEST_LOG || UNITY_EDITOR
            test.Stop();
            Log.Debug($"反射获取{typeof(TClassAttribute)}的class中带有{typeof(TMethodAttribute)}特性的方法(count:{result.Count()}),用时:{test.Elapsed.TotalMilliseconds}ms", loggerName: Log.PBBoxLoggerName);
#endif
            return result;
        }

        /// <summary>
        /// 获得所有使用该类型的Class,包括自身
        /// </summary>
        /// <param name="target"></param>
        /// <param name="includeAbstractClass"></param>
        /// <param name="assemblyNames"></param>
        /// <param name="domain"></param>
        /// <returns></returns>
        public static IEnumerable<Type> GetReferencingClass(this Type target, bool includeAbstractClass = false, IEnumerable<string> assemblyNames = null)
        {
            IEnumerable<Type> result = null;
            var allTypes = GetCurrentAssemblies()
                .Where(a => assemblyNames == null || assemblyNames.Count() == 0 || assemblyNames.Contains(a.GetName().Name))
                .SelectMany(a => a.GetTypes());
            if (target.IsClass)
            {
                if (target.IsSubclassOf(typeof(System.Attribute)))
                {
                    var attributeUsage = target.GetCustomAttribute<AttributeUsageAttribute>();
                    bool inherited = attributeUsage != null ? attributeUsage.Inherited : false;
                    result = allTypes.Where(t => (includeAbstractClass || !t.IsAbstract) && t.IsDefined(target, inherited));
                }
                else
                {
                    result = allTypes.Where(t => (includeAbstractClass || !t.IsAbstract) && (t.IsSubclassOf(target) || t == target));
                }
            }
            else if (target.IsInterface)
            {
                result = allTypes.Where(t => (includeAbstractClass || !t.IsAbstract) && target.IsAssignableFrom(t));
            }
            return result;
        }


    }
}