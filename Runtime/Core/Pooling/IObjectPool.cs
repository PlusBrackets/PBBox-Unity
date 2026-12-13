/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.Timing;

namespace PBBox.Core.Pooling
{

    /// <summary>
    /// 对象池持有者接口，一般用于池中对象创建时反向持有对象池的引用
    /// </summary>
    public interface IPoolHolder
    {
        /// <summary>
        /// 一般作为池化对象创建时传入池，当池被销毁时通常传入空对象
        /// </summary>
        /// <param name="pool"></param>
        /// <param name="rentedObject"></param>
        void BindPool(IObjectPool pool, object rentedObject);
    }

    /// <summary>
    /// 对象池中对象被租用时的处理接口
    /// </summary>
    public interface IPoolRentHandler
    {
        /// <summary>
        /// 当对象从对象池中被租用时调用
        /// </summary>
        void OnRentFromPool();
    }

    /// <summary>
    /// 对象池中对象被归还时的处理接口
    /// </summary>
    public interface IPoolReturnHandler
    {
        /// <summary>
        /// 当前对象版本，入池应自增
        /// </summary>
        int Version { get; }
        /// <summary>
        /// 当对象被归还到对象池中时调用
        /// </summary>
        void OnReturnToPool();
    }

    /// <summary>
    /// 对象池接口，定义了对象池的基本操作
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public interface IObjectPool<T> : IObjectPool where T : class
    {
        /// <summary>
        /// 从对象池中获取一个对象，若对象池为空则会创建一个新对象
        /// </summary>
        T Rent();
        /// <summary>
        /// 将对象归还到对象池中
        /// </summary>
        bool Return(T obj);
    }

    /// <summary>
    /// 异步对象池接口，定义了对象池的异步操作
    /// </summary>
    public interface IAsyncObjectPool : IObjectPool
    {
        /// <summary>
        /// 预创建指定数量的对象，中途可通过取消令牌取消操作，返回实际创建数量
        /// </summary>
        Task<int> PreCreateAsync(int count, CancellationToken cancellationToken);
    }

    /// <summary>
    /// 异步对象池接口，定义了对象池的异步操作
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public interface IAsyncObjectPool<T> : IAsyncObjectPool where T : class
    {
        /// <summary>
        /// 获取对象，若对象池为空则会异步创建一个新对象，创建成功但被取消时，创建的对象会返回池中
        /// </summary>
        Task<T> RentAsync(CancellationToken cancellationToken);
        /// <summary>
        /// 将对象归还到对象池中，若不是该池的对象则返回 false
        /// </summary>
        bool Return(T obj);
    }

    /// <summary>
    /// 对象池接口，定义了对象池的基本操作
    /// </summary>
    public interface IObjectPool : IDisposable
    {
        bool IsDisposed { get; }
        /// <summary>
        /// 获取对象池中当前可用对象的数量
        /// </summary>
        int Count { get; }
        /// <summary>
        /// 预创建指定数量的对象
        /// </summary>
        int PreCreate(int count);
        /// <summary>
        /// 将对象归还到对象池中，若不是该池的对象则返回 false
        /// </summary>
        bool Return(object obj);
        /// <summary>
        /// 清空对象池中的所有对象
        /// </summary>
        void Clear();
    }


    /// <summary>
    /// 支持空闲对象过期的对象池
    /// </summary>
    public interface ITimeoutCleanupPool
    {
        /// <summary>
        /// 计算对象过期时间使用的时钟
        /// </summary>
        IClock Clock { get; }
        /// <summary>
        /// 池中对象的空闲超时时间，超过该时间未被使用的对象将被视为过期
        /// </summary>
        float IdleTimeout { get; }
        ///// <summary>
        ///// 获取每次清理过期对象时允许销毁的最大对象数量
        ///// </summary>
        //int ClearExpiredMaxDestroyCount { get; }
        /// <summary>
        /// 是否开启自动修剪过期对象。
        /// </summary>
        bool IsRegisteredAutoClearn { get; protected internal set; }
        /// <summary>
        /// 修剪对象池中已过期的对象，最多销毁指定数量的对象，小于等于0表示不限制
        /// </summary>
        /// <param name="maxDestroyCount"></param>
        int ClearExpired(int maxDestroyCount = int.MaxValue);
    }
    
    public interface IObejctPoolFactory
    {
        IObjectPool CreatePool();
    }

    public interface IObjectPoolFactory<T, T2> where T : class
    {
        IObjectPool<T> CreatePool(T2 template);
    }

}