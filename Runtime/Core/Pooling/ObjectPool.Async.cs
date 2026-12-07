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
    public sealed partial class ObjectPool<T> : IObjectPoolAsync<T> where T : class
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
            if(cancellationToken.IsCancellationRequested)
            {
                return null;
            }
            T obj = null;
            if (_createAsyncFunc != null)
            {
                obj = await _createAsyncFunc(cancellationToken);
            }
            else
            {
                obj = CreateNewObj();
            }
            if (obj is IPoolHolder holder)
            {
                holder.BindPool(this, obj);
            }
            return obj;
        }

        public async Task<int> PreCreateAsync(int count, CancellationToken cancellationToken)
        {
            if(cancellationToken.IsCancellationRequested)
            {
                return 0;
            }
            int createdCount = 0;
            if (count > 0)
            {
                if (!_cachedItem.IsValid)
                {
                    var obj = await CreateNewObjAsync(cancellationToken);
                    if (obj != null)
                    {
                        _cachedItem = new Entry(obj, _clock.Now);
                        count--;
                        createdCount++;
                    }
                }
                if (!cancellationToken.IsCancellationRequested)
                {
                    for (int i = 0; i < count && _pool.Count < _listMaxSize; i++)
                    {
                        var obj = await CreateNewObjAsync(cancellationToken);
                        if (obj != null)
                        {
                            var entry = new Entry(obj, _clock.Now);
                            _pool.Add(entry);
                            createdCount++;
                        }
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
            if (_cachedItem.IsValid)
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
                if (cancellationToken.IsCancellationRequested)
                {
                    if (obj != null)
                    {
                        ReturnInternal(obj);
                    }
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