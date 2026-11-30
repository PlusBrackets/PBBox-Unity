/*--------------------------------------------------------
 *Copyright (c) 2016-2022 PlusBrackets
 *@update: 2022.12.12
 *@author: PlusBrackets
 --------------------------------------------------------*/
namespace PBBox
{
    ///// <summary>
    ///// 单例生命周期，单例创建或销毁时会触发调用对应函数
    ///// </summary>
    //public interface ISingletonLifecycle
    //{
    //    /// <summary>
    //    /// 单例创建时调用
    //    /// </summary>
    //    void OnCreateAsSingleton();
    //    /// <summary>
    //    /// 单例销毁时调用
    //    /// </summary>
    //    void OnDestroyAsSingleton();
    //}

    public interface ISingletonCreateHandler
    {
        /// <summary>
        /// 作为单例创建时调用
        /// </summary>
        void OnCreateAsSingleton();
    }

    public interface ISingletonDestroyHandler
    {
        /// <summary>
        /// 作为单例销毁时调用
        /// </summary>
        void OnDestroyAsSingleton();
    }
}