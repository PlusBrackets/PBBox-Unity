///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//using System;
//using System.Runtime.CompilerServices;
//using PBBox.Core.Singletons;
//
//namespace PBBox.Core.Pooling
//{
//    /// <summary>
//    /// 对象池管理器
//    /// </summary>
//    public sealed class ObjectPoolManager : IPoolManager, IPoolHub<Type>, IPoolHub<object>, IPoolHub<int>, ISingletonDestroyHandler, IDisposable
//    {
//        private ObjectPoolHub<Type> _pools = new ObjectPoolHub<Type>();
//        private ObjectPoolHub<object> _keyedPools = new ObjectPoolHub<object>();
//        private ObjectPoolHub<int> _intPools = new ObjectPoolHub<int>();
//        public bool IsDisposed { get; private set; } = false;
//
//        public void ClearPools()
//        {
//            _pools.ClearPools();
//            _keyedPools.ClearPools();
//            _intPools.ClearPools();
//        }
//
//        public void DisposePools()
//        {
//            _pools.DisposePools();
//            _keyedPools.DisposePools();
//            _intPools.DisposePools();
//        }
//
//        private void DisposeInternal()
//        {
//            if (IsDisposed)
//            {
//                return;
//            }
//            IsDisposed = true;
//            _pools.Dispose();
//            _keyedPools.Dispose();
//            _intPools.Dispose();
//            _pools = null;
//            _keyedPools = null;
//            _intPools = null;
//        }
//
//        void ISingletonDestroyHandler.OnDestroyAsSingleton()
//        {
//            DisposeInternal();
//        }
//
//        public void Dispose()
//        {
//            if (this == IPoolManager.InstanceRaw)
//            {
//                IPoolManager.Destroy();
//            }
//            else
//            {
//                DisposeInternal();
//            }
//        }
//
//        #region IPoolHub<Type> Implementation
//        public int IncrementPoolReferenceCount(Type key)
//        {
//            return _pools.IncrementPoolReferenceCount(key);
//        }
//
//        public int DecrementPoolReferenceCount(Type key)
//        {
//            return _pools.DecrementPoolReferenceCount(key);
//        }
//
//        public int GetPoolReferenceCount(Type key)
//        {
//            return _pools.GetPoolReferenceCount(key);
//        }
//
//        public bool RegisterPool(Type key, IObjectPool pool)
//        {
//            return _pools.RegisterPool(key, pool);
//        }
//
//        public TPool UnregisterPool<TPool>(Type key, TPool pool) where TPool : class, IObjectPool
//        {
//            return _pools.UnregisterPool(key, pool);
//        }
//
//        public IObjectPool<T> GetOrCreatePool<T>(Type key, Func<IObjectPool<T>> createPoolFunc) where T : class
//        {
//            return _pools.GetOrCreatePool(key, createPoolFunc);
//        }
//
//        public IObjectPool<T> GetOrCreatePool<T, T2>(Type key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc) where T : class
//        {
//            return _pools.GetOrCreatePool(key, template, createPoolFunc);
//        }
//
//        public TPool GetOrCreatePool<T, TPool>(Type key, Func<TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//        {
//            return _pools.GetOrCreatePool<T, TPool>(key, createPoolFunc);
//        }
//
//        public TPool GetOrCreatePool<T, T2, TPool>(Type key, T2 template, Func<T2, TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//        {
//            return _pools.GetOrCreatePool<T, T2, TPool>(key, template, createPoolFunc);
//        }
//
//        public T Rent<T>(Type key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
//        {
//            return _pools.Rent(key, createPoolFunc);
//        }
//
//        public T Rent<T, T2>(Type key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
//        {
//            return _pools.Rent(key, template, createPoolFunc);
//        }
//
//        public bool Return<T>(Type key, T obj) where T : class
//        {
//            return _pools.Return(key, obj);
//        }
//
//        public bool Return(Type key, object obj)
//        {
//            return _pools.Return(key, obj);
//        }
//        #endregion
//
//        #region IPoolHub<object> Implementation
//        public int IncrementPoolReferenceCount(object key)
//        {
//            return _keyedPools.IncrementPoolReferenceCount(key);
//        }
//
//        public int DecrementPoolReferenceCount(object key)
//        {
//            return _keyedPools.DecrementPoolReferenceCount(key);
//        }
//
//        public int GetPoolReferenceCount(object key)
//        {
//            return _keyedPools.GetPoolReferenceCount(key);
//        }
//
//        public bool RegisterPool(object key, IObjectPool pool)
//        {
//            return _keyedPools.RegisterPool(key, pool);
//        }
//
//        public TPool UnregisterPool<TPool>(object key, TPool pool) where TPool : class, IObjectPool
//        {
//            return _keyedPools.UnregisterPool(key, pool);
//        }
//
//        public IObjectPool<T> GetOrCreatePool<T>(object key, Func<IObjectPool<T>> createPoolFunc) where T : class
//        {
//            return _keyedPools.GetOrCreatePool(key, createPoolFunc);
//        }
//
//        public IObjectPool<T> GetOrCreatePool<T, T2>(object key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc) where T : class
//        {
//            return _keyedPools.GetOrCreatePool(key, template, createPoolFunc);
//        }
//
//        public TPool GetOrCreatePool<T, T2, TPool>(object key, T2 template, Func<T2, TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//        {
//            return _keyedPools.GetOrCreatePool<T, T2, TPool>(key, template, createPoolFunc);
//        }
//        
//        public TPool GetOrCreatePool<T, TPool>(object key, Func<TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//        {
//            return _keyedPools.GetOrCreatePool<T, TPool>(key, createPoolFunc);
//        }
//
//        public T Rent<T>(object key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
//        {
//            return _keyedPools.Rent(key, createPoolFunc);
//        }
//
//        public T Rent<T, T2>(object key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
//        {
//            return _keyedPools.Rent(key, template, createPoolFunc);
//        }
//
//        public bool Return<T>(object key, T obj) where T : class
//        {
//            return _keyedPools.Return(key, obj);
//        }
//
//        public bool Return(object key, object obj)
//        {
//            return _keyedPools.Return(key, obj);
//        }
//        #endregion
//
//        #region IPoolHub<int> Implementation
//        public int IncrementPoolReferenceCount(int key)
//        {
//            return _intPools.IncrementPoolReferenceCount(key);
//        }
//
//        public int DecrementPoolReferenceCount(int key)
//        {
//            return _intPools.DecrementPoolReferenceCount(key);
//        }
//
//        public int GetPoolReferenceCount(int key)
//        {
//            return _intPools.GetPoolReferenceCount(key);
//        }
//
//        public bool RegisterPool(int key, IObjectPool pool)
//        {
//            return _intPools.RegisterPool(key, pool);
//        }
//
//        public TPool UnregisterPool<TPool>(int key, TPool pool) where TPool : class, IObjectPool
//        {
//            return _intPools.UnregisterPool(key, pool);
//        }
//
//        public IObjectPool<T> GetOrCreatePool<T>(int key, Func<IObjectPool<T>> createPoolFunc) where T: class
//        {
//            return _intPools.GetOrCreatePool(key, createPoolFunc);
//        }
//
//        public IObjectPool<T> GetOrCreatePool<T, T2>(int key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc) where T : class
//        {
//            return _intPools.GetOrCreatePool(key, template, createPoolFunc);
//        }
//
//        public TPool GetOrCreatePool<T, TPool>(int key, Func<TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//        {
//            return _intPools.GetOrCreatePool<T, TPool>(key, createPoolFunc);
//        }
//
//        public TPool GetOrCreatePool<T, T2, TPool>(int key, T2 template, Func<T2, TPool> createPoolFunc = null) where TPool : class, IObjectPool<T> where T : class
//        {
//            return _intPools.GetOrCreatePool<T, T2, TPool>(key, template, createPoolFunc);
//        }
//
//        public T Rent<T>(int key, Func<IObjectPool<T>> createPoolFunc = null) where T : class
//        {
//            return _intPools.Rent(key, createPoolFunc);
//        }
//
//        public T Rent<T, T2>(int key, T2 template, Func<T2, IObjectPool<T>> createPoolFunc = null) where T : class
//        {
//            return _intPools.Rent(key, template, createPoolFunc);
//        }
//
//        public bool Return<T>(int key, T obj) where T : class
//        {
//            return _intPools.Return(key, obj);
//        }
//
//        public bool Return(int key, object obj)
//        {
//            return _intPools.Return(key, obj);
//        }
//        #endregion
//    }
//}