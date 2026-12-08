/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;
using PBBox.Core.Singletons;

namespace PBBox.Core.Pooling
{
    /// <summary>
    /// 对象池管理器
    /// </summary>
    public sealed class ObjectPoolManager : IPoolManager, ISingletonDestroyHandler, IDisposable
    {
        private ObjectPoolHub<Type> _pools = new ObjectPoolHub<Type>();
        private ObjectPoolHub<object> _keyedPools = new ObjectPoolHub<object>();
        private ObjectPoolHub<int> _intPools = new ObjectPoolHub<int>();

        public bool RegisterPool<T>(IObjectPool<T> pool) where T : class
            => _pools.RegisterPool(typeof(T), pool);

        public bool RegisterPool<T>(object key, IObjectPool<T> pool) where T : class
            => _keyedPools.RegisterPool(key, pool);

        public bool RegisterPool<T>(int key, IObjectPool<T> pool) where T : class
            => _intPools.RegisterPool(key, pool);

        public bool UnregisterPool<T>(out IObjectPool<T> pool) where T : class
            => _pools.UnregisterPool(typeof(T), out pool);

        public bool UnregisterPool<T>(object key, out IObjectPool<T> pool) where T : class
            => _keyedPools.UnregisterPool(key, out pool);

        public bool UnregisterPool<T>(int key, out IObjectPool<T> pool) where T : class
            => _intPools.UnregisterPool(key, out pool);


        public IObjectPool<T> GetOrCreatePool<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => _pools.GetOrCreatePool(typeof(T), createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T, T2>(T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => _pools.GetOrCreatePool(typeof(T), template, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => _keyedPools.GetOrCreatePool(key, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T, T2>(object key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => _keyedPools.GetOrCreatePool(key, template, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => _intPools.GetOrCreatePool(key, createPoolFunc);

        public IObjectPool<T> GetOrCreatePool<T, T2>(int key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => _intPools.GetOrCreatePool(key, template, createPoolFunc);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => _pools.Rent(typeof(T), createPoolFunc);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T, T2>(T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => _pools.Rent(typeof(T), template, createPoolFunc);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => _keyedPools.Rent(key, createPoolFunc);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T, T2>(object key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => _keyedPools.Rent(key, template, createPoolFunc);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
            => _intPools.Rent(key, createPoolFunc);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Rent<T, T2>(int key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
            => _intPools.Rent(key, template, createPoolFunc);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(T obj) where T : class
            => _pools.Return(typeof(T), obj);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(object key, T obj) where T : class
            => _keyedPools.Return(key, obj);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Return<T>(int key, T obj) where T : class
            => _intPools.Return(key, obj);


        public void ClearPools()
        {
            _pools.ClearPools();
            _keyedPools.ClearPools();
            _intPools.ClearPools();
        }

        public void DisposePools()
        {
            _pools.DisposePools();
            _keyedPools.DisposePools();
            _intPools.DisposePools();
        }

        private void DisposeInternal()
        {
            _pools.Dispose();
            _keyedPools.Dispose();
            _intPools.Dispose();
            _pools = null;
            _keyedPools = null;
            _intPools = null;
        }

        void ISingletonDestroyHandler.OnDestroyAsSingleton()
        {
            DisposeInternal();
        }

        public void Dispose()
        {
            if (this == IPoolManager.InstanceRaw)
            {
                IPoolManager.Destroy();
            }
            else
            {
                DisposeInternal();
            }
        }

    }
}