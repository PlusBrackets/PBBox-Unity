/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PBBox.Core.Collections;
using PBBox.Core.Pooling;

namespace PBBox.Core.Events
{
    public abstract class SubjectBase<THandler> : IEventSubject where THandler : Delegate
    {
        protected readonly SortedDictionary<short, IndexedList<THandler>> _handlers;
        private int _emptyBucketCount = 0;
        protected bool _isPublishing = false;
        private int _initialCapacity = 32;

        public void SetIntialCapacity(int initialCapacity)
        {
            _initialCapacity = initialCapacity;
        }

        public SubjectBase()
        {
            _handlers = new SortedDictionary<short, IndexedList<THandler>>();
            _initialCapacity = 16;
        }

        public SubjectBase(int initialCapacity)
        {
            _handlers = new SortedDictionary<short, IndexedList<THandler>>();
            _initialCapacity = initialCapacity;
        }

        protected void AddHandler(THandler handler, short order)
        {
            if (!_handlers.TryGetValue(order, out var bucket))
            {
                bucket = new IndexedList<THandler>(true, _initialCapacity);
                _handlers[order] = bucket;
                _emptyBucketCount++;
            }
            //直接加，事件本质不应该重复添加。
            bucket.Add(handler);
            if (bucket.Count == 1)
            {
                _emptyBucketCount--;
            }
        }

        protected void RemoveHandler(THandler handler, short order)
        {
            if (!_handlers.TryGetValue(order, out var bucket))
            {
                return;
            }
            if (!bucket.Remove(handler, !_isPublishing))
            {
                return;
            }
            if (bucket.Count == 0)
            {
                _emptyBucketCount++;
                TryClearEmptyBuckets();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void TryClearEmptyBuckets()
        {
            if (_emptyBucketCount > 8)
            {
                var keysToRemove = ObjectPool.Global.RentList<short>();
                foreach (var kvp in _handlers)
                {
                    if (kvp.Value.Count == 0)
                    {
                        keysToRemove.Add(kvp.Key);
                        _emptyBucketCount--;
                    }
                }
                foreach (var key in keysToRemove)
                {
                    _handlers.Remove(key);
                }
                ObjectPool.Global.Return(keysToRemove);
            }
        }

        protected abstract THandler ToWapperHandlerForSubscribe(Delegate handler);

        public EventSubscription Subscribe(Delegate handler, short order = 0)
        {
            var wrapperHandler = ToWapperHandlerForSubscribe(handler);
            AddHandler(wrapperHandler, order);
            return new EventSubscription(this, handler, order);
        }

        /// <summary>
        /// 取消订阅指定的事件处理器，需要和实际类型匹配，若不匹配请使用EventSubscription进行取消。
        /// </summary>
        public void Unsubscribe(Delegate handler, short order = 0)
        {
            if (handler is THandler typedHandler)
            {
                RemoveHandler(typedHandler, order);
            }
            else
            {
                throw new ArgumentException("Handler is not of the correct type.", nameof(handler));
            }
        }
    }

}