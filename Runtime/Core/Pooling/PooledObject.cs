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
}