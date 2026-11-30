/*--------------------------------------------------------
 *Copyright (c) 2016-2026 PlusBrackets
 *@update: 2026.11.30
 *@author: PlusBrackets
 --------------------------------------------------------*/

using System;
using System.Runtime.CompilerServices;
using PBBox.Pool;

namespace PBBox
{
    /// <summary>
    /// 方便在使用对象池对象时自动归还对象，可配和using使用，或自行调用Dispose归还
    /// </summary>
    public struct PooledObject : IDisposable
    {
        private object _obj;
        private IObjectPool _pool;

        public PooledObject(object obj, IObjectPool pool)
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
    }

    public static partial class PBExtensions
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(this IObjectPool<T> pool, out T obj) where T : class
        {
            obj = pool.Rent();
            return new PooledObject(obj, pool);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(this IPoolManager manager, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = manager.GetPool<T>(createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PooledObject Rent<T>(this IPoolManager manager, object key, out T obj, Func<IObjectPool<T>> createPoolFunc = null) where T : class
        {
            var pool = manager.GetPool<T>(key, createPoolFunc);
            if (pool != null)
            {
                obj = pool.Rent();
                return new PooledObject(obj, pool);
            }
            obj = null;
            return default;
        }
    }
}