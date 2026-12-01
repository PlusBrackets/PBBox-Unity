/*--------------------------------------------------------
 *Copyright (c) 2016-2022 PlusBrackets
 *@update: 2022.12.12
 *@author: PlusBrackets
 --------------------------------------------------------*/
namespace PBBox
{
    /// <summary>
    /// 单例创建处理接口
    /// </summary>
    public interface ISingletonCreateHandler
    {
        /// <summary>
        /// 作为单例创建时调用
        /// </summary>
        void OnCreateAsSingleton();
    }

    /// <summary>
    /// 单例销毁处理接口
    /// </summary>
    public interface ISingletonDestroyHandler
    {
        /// <summary>
        /// 作为单例销毁时调用
        /// </summary>
        void OnDestroyAsSingleton();
    }
}