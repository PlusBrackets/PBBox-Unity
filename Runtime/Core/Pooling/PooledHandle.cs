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
        private IObjectPool<T> _pool;
        private int _version;

        public T Object => _obj;
        public IObjectPool<T> Pool => _pool;
        public bool IsValid => _obj != null && _pool != null;

        public PooledHandle(T obj, IObjectPool<T> pool)
        {
            _obj = obj;
            _pool = pool;
            _version = obj is IPoolReturnHandler pooledVersion ? pooledVersion.Version : 0;
        }

        public PooledHandle(T obj, IObjectPool<T> pool, int version)
        {
            _obj = obj;
            _pool = pool;
            _version = version;
        }

        public void Dispose()
        {
            if (_pool != null && !_pool.IsDisposed)
            {
                if (_obj is IPoolReturnHandler pooledVersion)
                {
                    if (pooledVersion.Version == _version)
                    {
                        _pool.Return(_obj);
                    }
                }
                else
                {
                    _pool.Return(_obj);
                }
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
            return new PooledHandle(pooledObject._obj, pooledObject._pool, pooledObject._version);
        }
    }

    /// <summary>
    /// 方便在使用对象池对象时自动归还对象，可配和using使用，或自行调用Dispose归还
    /// </summary>
    public struct PooledHandle : IDisposable
    {
        private object _obj;
        private IObjectPool _pool;
        private int _version;

        public object Object => _obj;
        public IObjectPool Pool => _pool;
        public bool IsValid => _obj != null && _pool != null;

        public PooledHandle(object obj, IObjectPool pool)
        {
            _obj = obj;
            _pool = pool;
            _version = obj is IPoolReturnHandler pooledVersion ? pooledVersion.Version : 0;
        }

        public PooledHandle(object obj, IObjectPool pool, int version)
        {
            _obj = obj;
            _pool = pool;
            _version = version;
        }

        public void Dispose()
        {
            if (_pool != null && !_pool.IsDisposed)
            {
                if (_obj is IPoolReturnHandler handler)
                {
                    if (handler.Version == _version)
                    {
                        _pool.Return(_obj);
                    }
                }
                else
                {
                    _pool.Return(_obj);
                }
            }
            _obj = null;
            _pool = null;
        }

        public PooledHandle<T> Convert<T>() where T : class
        {
            if (_obj is T tObj && _pool is IObjectPool<T> tPool)
            {
                return new PooledHandle<T>(tObj, tPool, _version);
            }
            Log.Error($"Cannot convert object of type {_obj.GetType()} to type {typeof(T)}.", "PooledObject", Log.PBBoxLoggerName);
            return default;
        }
    }
}