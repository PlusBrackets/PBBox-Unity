/*--------------------------------------------------------
 *Copyright (c) 2016-2025 PlusBrackets
 *@update: 2025.05.06
 *@author: PlusBrackets
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine.PlayerLoop;

namespace PBBox
{
    /// <summary>
    /// 单例接口，继承ISingleton<T>可以使用单例模式
    /// 若T是接口或抽像类型，则需要有具体的实现类型，在程序运行时调用进行初始化配置。
    /// 若有多个实现类型，可以使用SingletonPriorityAttribute来设置优先级，或是自行初始化设置
    /// 不支持同一个类继承多个ISingleton<T>，可能会有冲突
    /// </summary>
    /// <typeparam name="T"></typeparam>

    public interface ISingleton<T> : ISingleton where T : class, ISingleton
    {
        protected static Lazy<T> s_Instance = new Lazy<T>(CreateInstance);
        protected static Type s_InstanceType;
        //private static readonly object s_Locker = new object();

        public static event Action OnCreateEvent;
        public static event Action OnDestroyEvent;
        /// <summary>
        /// 获取Instance，若无则创建
        /// </summary>

        public static T Instance => s_Instance.Value;//GetInstance();
        /// <summary>
        /// 直接访问Instance，不进行HasInstance判定
        /// </summary>
        public static T InstanceRaw => s_Instance.IsValueCreated ? s_Instance.Value : null;

        /// <summary>
        /// 获得Instance，若无则创建
        /// </summary>
        /// <returns></returns>
        public static T GetInstance()
        {
            //if (!HasInstance())
            //{
            //    Create();
            //}
            //return Volatile.Read(ref s_Instance);
            return s_Instance.Value;
        }

        /// <summary>
        /// 获取单例的具体类型
        /// </summary>
        /// <returns></returns>
        public static Type GetInstanceType()
        {
            if (s_InstanceType == null)
            {
                s_InstanceType = typeof(T);
            }
            return s_InstanceType;
        }

        /// <summary>
        /// 检查是否有单例实例，不会触发创建
        /// </summary>
        /// <returns></returns>
        public static bool HasInstance()
        {
            return s_Instance.IsValueCreated;
            //? 不由这里处理UnityObject的Destroy问题，应保证GameObject的Destroy和单例的生命周期一致
//            bool hasInstance = s_Instance.IsValueCreated;
//#if UNITY_5_3_OR_NEWER
//            if (hasInstance && s_Instance.Value is UnityEngine.Object uObj)
//            {
//                return uObj != null;
//            }
//#endif
//            return hasInstance;
        }

        private static T CreateInstance()
        {
            if (!s_IsInitialized)
            {
                InitInstanceTypes();
            }
            if (s_InstanceType == null)
            {
                s_InstanceType = typeof(T);
            }
            T instance;
            //TODO 添加工厂模式避免AOT中CreateInstance失败以及提高性能和拓展构建方式
            if (s_InstanceType.IsDefined(typeof(CustomSingletonCreatorAttribute), false))
            {
                CustomSingletonCreatorAttribute attribute = Attribute.GetCustomAttribute(s_InstanceType, typeof(CustomSingletonCreatorAttribute), false) as CustomSingletonCreatorAttribute;
                instance = attribute.CreateInstance<T>(s_InstanceType);
            }
            else
            {
                if (typeof(T) != s_InstanceType)
                {
                    instance = Activator.CreateInstance(s_InstanceType) as T;
                }
                else
                {
                    instance = Activator.CreateInstance<T>();
                }
            }
            if (instance != null)
            {
                if (instance is ISingletonCreateHandler handler)
                {
                    handler.OnCreateAsSingleton();
                }
                OnCreateEvent?.Invoke();
            }
            return instance;
        }

        /// <summary>
        /// 创建单例，若已有单例实例，则会创建失败
        /// </summary>
        public static void Create()
        {
            var _ = s_Instance.Value;
        }

        /// <summary>
        /// 销毁单例，若需要做特殊处理，可以使用ISingletonLifecycle或CustomSingletonDestroyerAttribute进行处理。
        /// </summary>
        public static void Destroy()
        {
            if (!s_Instance.IsValueCreated)
            {
                return;
            }
            var instance = s_Instance.Value;
            s_Instance = new Lazy<T>(CreateInstance);
            if (instance is ISingletonDestroyHandler handler)
            {
                handler.OnDestroyAsSingleton();
            }
            OnDestroyEvent?.Invoke();
            if (s_InstanceType.IsDefined(typeof(CustomSingletonDestroyerAttribute), false))
            {
                var attribute = Attribute.GetCustomAttribute(s_InstanceType, typeof(CustomSingletonDestroyerAttribute), false) as CustomSingletonDestroyerAttribute;
                attribute.DestroyInstance(instance);
            }
        }

        /// <summary>
        /// 直接设置单例，若已有单例实例，则会先销毁先前的实例再设置
        /// </summary>
        /// <param name="newInstance"></param>
        public static void SetInstance(T newInstance)
        {
            if (s_Instance.IsValueCreated)
            {
                Destroy();
            }
            if(newInstance == null)
            {
                return;
            }
            s_Instance = new Lazy<T>(() => newInstance);
            if (s_Instance.Value is ISingletonCreateHandler handler)
            {
                handler.OnCreateAsSingleton();
            }
            OnCreateEvent?.Invoke();
        }

        /// <summary>
        /// 设置单例类型，若已有单例实例，则需要先销毁先前的实例再设置，否则设置失败
        /// </summary>
        /// <param name="type"></param>
        public static bool SetInstanceType<TType>() where TType : T
        {
            return SetInstanceType(typeof(TType));
        }

        /// <summary>
        /// 设置单例类型，若已有单例实例，则需要先销毁先前的实例再设置，否则设置失败
        /// </summary>
        /// <param name="type"></param>
        public static bool SetInstanceType(Type type)
        {
            if (s_InstanceType == type)
            {
                return true;
            }
            if (HasInstance())
            {
                Log.Error($"Instance already exists. Use Destroy() to remove the existing instance before setting a new type.", nameof(T), Log.PBBoxLoggerName);
                return false;
            }
            s_InstanceType = type;
            return true;
        }
    }
}