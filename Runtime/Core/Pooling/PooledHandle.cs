/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;

namespace PBBox.Core.Pooling
{
    /// <summary>
    /// 方便在使用对象池对象时自动归还对象，可配和using使用，或自行调用Dispose归还
    /// </summary>
    public struct PooledHandle<T> : IDisposable where T: class
    {
        private T _obj;
        private IObjectPool _pool;

        public T Object => _obj;
        public IObjectPool Pool => _pool;
        public bool IsValid => _obj != null && _pool != null;

        public PooledHandle(T obj, IObjectPool pool)
        {
            _obj = obj;
            _pool = pool;
        }

        public void Dispose()
        {
            if (_pool != null && !_pool.IsDisposed)
            {
                _pool.Return(_obj);
            }
            _obj = null;
            _pool = null;
        }

        public static implicit operator T(PooledHandle<T> pooledObject)
        {
            return pooledObject._obj;
        }

        public static implicit operator PooledHandle(PooledHandle<T> pooledObject)
        {
            return new PooledHandle(pooledObject._obj, pooledObject._pool);
        }
    }

    /// <summary>
    /// 方便在使用对象池对象时自动归还对象，可配和using使用，或自行调用Dispose归还
    /// </summary>
    public struct PooledHandle : IDisposable
    {
        private object _obj;
        private IObjectPool _pool;

        public object Object => _obj;
        public IObjectPool Pool => _pool;
        public bool IsValid => _obj != null && _pool != null;

        public PooledHandle(object obj, IObjectPool pool)
        {
            _obj = obj;
            _pool = pool;
        }

        public void Dispose()
        {
            _pool?.Return(_obj);
            _obj = null;
            _pool = null;
        }

        public PooledHandle<T> Convert<T>() where T : class
        {
            if (_obj is T tObj)
            {
                return new PooledHandle<T>(tObj, _pool);
            }
            Log.Error($"Cannot convert object of type {_obj.GetType()} to type {typeof(T)}.", "PooledObject", Log.PBBoxLoggerName);
            return default;
        }
    }
}