/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.Timing;

namespace PBBox.Core.Pooling
{
    public sealed partial class ObjectPool<T> : IAsyncObjectPool<T> where T : class
    {
        private readonly Func<CancellationToken, Task<T>> _createAsyncFunc;
        public ObjectPool(Func<CancellationToken, Task<T>> createAsyncFunc, Func<T> createFunc, Action<T> onRent = null, Action<T> onReturn = null, Action<T> onDestroy = null, int initialCapacity = 10, int maxSize = 10000)
        : this(createFunc, onRent, onReturn, onDestroy, initialCapacity, maxSize)
        {
            _createAsyncFunc = createAsyncFunc ?? throw new ArgumentNullException(nameof(createAsyncFunc));
        }

        public ObjectPool(Func<CancellationToken, Task<T>> createAsyncFunc, Func<T> createFunc, ObjectPoolParams poolParams, Action<T> onRent = null, Action<T> onReturn = null, Action<T> onDestroy = null)
        : this(createFunc, poolParams, onRent, onReturn, onDestroy)
        {
            _createAsyncFunc = createAsyncFunc ?? throw new ArgumentNullException(nameof(createAsyncFunc));
        }

        private async Task<T> CreateNewObjAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
            T obj = null;
            if (_createAsyncFunc != null)
            {
                obj = await _createAsyncFunc(cancellationToken);
                if (IsDisposed)
                {
                    if (obj != null)
                    {
                        DestroyObj(obj);
                    }
                    return null;
                }
                if (obj is IPoolHolder holder)
                {
                    holder.BindPool(this, obj);
                }
            }
            else
            {
                obj = CreateNewObj();
            }
            return obj;
        }

        public async Task<int> PreCreateAsync(int count, CancellationToken cancellationToken)
        {
            int createdCount = 0;
            if (count > 0)
            {
                if (_cachedItem.Item != null && !cancellationToken.IsCancellationRequested)
                {
                    var obj = await CreateNewObjAsync(cancellationToken);
                    if (obj == null || !ReturnOrDestroy(obj))
                    {
                        // 如果返回失败，说明池已满，已销毁对象
                        return createdCount;
                    }
                    createdCount++;
                    count--;
                }
                if (!cancellationToken.IsCancellationRequested)
                {
                    for (int i = 0; i < count && _pool.Count < _listMaxSize; i++)
                    {
                        var obj = await CreateNewObjAsync(cancellationToken);
                        if (obj == null || !ReturnOrDestroy(obj))
                        {
                            break;
                        }
                        createdCount++;
                        if (cancellationToken.IsCancellationRequested)
                        {
                            break;
                        }
                    }
                }
            }
            return createdCount;
        }

        public async Task<T> RentAsync(CancellationToken cancellationToken)
        {
            if(cancellationToken.IsCancellationRequested)
            {
                return null;
            }
            T obj;
            if (_cachedItem.Item != null)
            {
                obj = _cachedItem.Item;
                _cachedItem = default;
            }
            else if (_pool.Count > 0)
            {
                int lastIndex = _pool.Count - 1;
                obj = _pool[lastIndex].Item;
                _pool.RemoveAt(lastIndex);
            }
            else
            {
                obj = await CreateNewObjAsync(cancellationToken);
                if (obj == null)
                {
                    return null;
                }
                else if (cancellationToken.IsCancellationRequested)
                {
                    ReturnOrDestroy(obj);
                    return null;
                }
            }
            if (obj is IPoolRentHandler handler)
            {
                handler.OnRentFromPool();
            }
            _onRent?.Invoke(obj);
            return obj;
        }
    }
}