/*--------------------------------------------------------
 *Copyright (c) 2016-2026 PlusBrackets
 *@update: 2026.11.12
 *@author: PlusBrackets
 --------------------------------------------------------*/
using System;
using PBBox.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Collections;

namespace PBBox.Collections
{
    /// <summary>
    /// <para>有序的索引列表集合</para>
    /// <para>遍历期间的添加、移除和清空操作会延迟到最外层遍历结束后按顺序应用。</para>
    /// <para>Count和Contains反映已提交的集合；不要直接修改遍历得到的桶或原始列表。</para>
    /// <para>手动使用枚举器时必须调用Dispose，以便结束遍历并应用待处理操作。</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class SortedIndexedList<T> : IEnumerable<KeyValuePair<int, IndexedList<T>>>, IEnumerable where T : Delegate
    {
        private const int MAX_CACHED_SUBSCRIPTION_BUCKET_DEFAULT = 8;
        private SortedDictionary<int, IndexedList<T>> _orderedBuckets = new SortedDictionary<int, IndexedList<T>>();
        private bool _keepInBucketItemOrderly = true;
        private int? _inBucketListCapacity;
        /// <summary>
        /// 最大缓存的订阅桶数量，超过该数量时会移除空的订阅桶
        /// </summary>
        public int MaxCachedSubscriptionsBucket { get; set; } = MAX_CACHED_SUBSCRIPTION_BUCKET_DEFAULT;
        /// <summary>
        /// 是否保持订阅桶内的项有序
        /// </summary>
        public bool KeepInBucketItemOrderly => _keepInBucketItemOrderly;

        public int Count { get; private set; }
        private int _iterationDepth;
        private bool _legacyIteration;
        private List<AddRemoveOperation> _pendingOperations;

        public SortedIndexedList()
        {
            _keepInBucketItemOrderly = true;
            _inBucketListCapacity = null;
        }

        public SortedIndexedList(bool keepInBucketItemOrderly = true)
        {
            _keepInBucketItemOrderly = keepInBucketItemOrderly;
            _inBucketListCapacity = null;
        }

        public SortedIndexedList(int inBucketListCapacity, bool keepInBucketItemOrderly = true)
        {
            _keepInBucketItemOrderly = keepInBucketItemOrderly;
            _inBucketListCapacity = inBucketListCapacity;
        }

        public static SortedIndexedList<T> Create(bool keepInBucketItemOrderly = true, int? inBucketListCapacity = null)
        {
            return inBucketListCapacity.HasValue
                ? new SortedIndexedList<T>(inBucketListCapacity.Value, keepInBucketItemOrderly)
                : new SortedIndexedList<T>(keepInBucketItemOrderly);
        }

        /// <summary>
        /// 设置集合的参数
        /// </summary>
        /// <param name="keepInBucketItemOrderly"></param>
        /// <param name="inBucketListCapacity"></param>
        /// <returns>False表示未能完全应用参数，存在已填充的集合</returns>
        public bool SetCollectionParameter(bool keepInBucketItemOrderly, int? inBucketListCapacity = null, int? maxCachedSubscriptionsBucket = null)
        {
            bool result = true;
            if (_orderedBuckets != null && _orderedBuckets.Count > 0)
            {
                //提示无法将参数应用到已存在的indexedList中，新建的集合将使用新的参数，最好是在集合为空时设置参数，或者Clear后设置
                Log.Warning("Cannot apply collection parameters to an already populated collection. But new collections will use the new parameters. It is recommended to set parameters when the collection is empty or after calling Clear.", nameof(SortedIndexedList<T>), Log.PBBoxLoggerName);
                result = false;
            }
            _keepInBucketItemOrderly = keepInBucketItemOrderly;
            _inBucketListCapacity = inBucketListCapacity;
            MaxCachedSubscriptionsBucket = maxCachedSubscriptionsBucket ?? MAX_CACHED_SUBSCRIPTION_BUCKET_DEFAULT;
            return result;
        }

        ///// <summary>
        ///// 兼容旧的手动遍历标记。集合枚举器现在会自动管理遍历状态。
        ///// </summary>
        ///// <param name="iterating"></param>
        ///// <param name="order"></param>
        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //[Obsolete("Iteration is tracked automatically by the enumerator. Dispose the enumerator after use.")]
        //public void SetIterating(bool iterating, int order)
        //{
        //    if (iterating && _iterationDepth == 0)
        //    {
        //        _legacyIteration = true;
        //        _iterationDepth++;
        //    }
        //    else if (!iterating && _legacyIteration)
        //    {
        //        _legacyIteration = false;
        //        EndIteration();
        //    }
        //}

        /// <summary>
        /// 应用所有待处理的添加和移除操作
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ApplyPendingOperations()
        {
            if (_pendingOperations == null) return;
            if (_iterationDepth > 0)
            {
                Log.Error("Cannot apply pending operations while iterating.", nameof(SortedIndexedList<T>), Log.PBBoxLoggerName);
                return;
            }
            foreach (var op in _pendingOperations)
            {
                if (op.IsClear)
                {
                    Clear();
                }
                else if (op.IsAdd)
                {
                    TryAdd(op.Handler, op.Order);
                }
                else
                {
                    TryRemove(op.Handler, op.Order);
                }
            }
            _pendingOperations.Clear();
        }

        ///// <summary>
        ///// <para>遍历当前集合中的所有桶，并对每个桶的原始IndexedList项目列表执行指定的操作</para>
        ///// <para>在遍历过程中，对集合的修改会被延迟处理，直到遍历结束后应用</para>
        ///// <para>传入的列表只可读取，其中的项目可能为null（已被移除但仍占据位置）</para>
        ///// </summary>
        ///// <param name="handle"></param>
        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //public void ForEach(Action<List<T>> handle)
        //{
        //    foreach (var kvp in this)
        //    {
        //        handle(kvp.Value.RawItems);
        //    }
        //}

        /// <summary>
        /// 遍历当前集合中的所有有效项
        /// </summary>
        /// <param name="handle"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ForEach(Action<T> handle)
        {
            foreach (var kvp in this)
            {
                var rawItems = kvp.Value.RawItems;
                var count = rawItems.Count;
                for (int i = 0; i < count; i++)
                {
                    var item = rawItems[i];
                    if (item != null)
                    {
                        handle(item);
                    }
                }
            }
        }

        private bool TryQueueAddOperation(T handler, int order, IndexedList<T> list)
        {
            bool result = true;
            if (_pendingOperations == null)
            {
                _pendingOperations = new List<AddRemoveOperation>();
            }
            int existingIndex = FindLastPendingOperation(handler, order, out bool cleared);
            if (existingIndex < 0)
            {
                if (!cleared && list != null && list.Contains(handler))
                {
                    //此前没有同类的待处理操作，但列表中已经存在该处理器，不能重复添加
                    result = false;
                }
                else
                {
                    //之前没有同类操作，可以添加
                    _pendingOperations.Add(new AddRemoveOperation(true, handler, order));
                }
            }
            else
            {
                var existingOp = _pendingOperations[existingIndex];
                if (!existingOp.IsAdd)
                {
                    //最近的是移除操作，可以添加
                    _pendingOperations.Add(new AddRemoveOperation(true, handler, order));
                }
                else
                {
                    //最近的是添加操作，不能重复添加
                    result = false;
                }
            }
#if PB_TEST_LOG || UNITY_EDITOR
            Log.Warning($"处于遍历中，尝试添加AddRemoveOperation: IsAdd={true}, Handler={handler}, Order={order} QueueSuccess={result}，此操作性能消耗较高，建议避免在遍历过程中频繁进行", nameof(SortedIndexedList<T>), Log.PBBoxLoggerName);
#endif
            return result;
        }

        private bool TryQueueRemoveOperation(T handler, int order, IndexedList<T> list)
        {
            bool result = true;
            if (_pendingOperations == null)
            {
                _pendingOperations = new List<AddRemoveOperation>();
            }
            int existingIndex = FindLastPendingOperation(handler, order, out bool cleared);
            if (existingIndex < 0)
            {
                if (!cleared && list != null && list.Contains(handler))
                {
                    //此前没有同类的待处理操作，但列表中存在该处理器，可以移除
                    _pendingOperations.Add(new AddRemoveOperation(false, handler, order));
                }
                else
                {
                    //此前没有同类的待处理操作，且列表中不存在该处理器，无法移除
                    result = false;
                }
            }
            else
            {
                var existingOp = _pendingOperations[existingIndex];
                if (existingOp.IsAdd)
                {
                    //最近的是添加操作，可以移除
                    _pendingOperations.Add(new AddRemoveOperation(false, handler, order));
                }
                else
                {
                    //最近的是移除操作，不能重复移除
                    result = false;
                }
            }
#if PB_TEST_LOG || UNITY_EDITOR
            Log.Warning($"处于遍历中，尝试添加AddRemoveOperation: IsAdd={false}, Handler={handler}, Order={order} QueueSuccess={result}，此操作性能消耗较高，建议避免在遍历过程中频繁进行", nameof(SortedIndexedList<T>), Log.PBBoxLoggerName);
#endif
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int FindLastPendingOperation(T handler, int order, out bool cleared)
        {
            cleared = false;
            for (int i = _pendingOperations.Count - 1; i >= 0; i--)
            {
                var op = _pendingOperations[i];
                if (op.IsClear)
                {
                    cleared = true;
                    break;
                }
                if (op.Order == order && EqualityComparer<T>.Default.Equals(op.Handler, handler))
                {
                    return i;
                }
            }
            return -1;
        }

        public bool TryAdd(T handler, int order = 0)
        {
            if (handler == null) return false;
            if (_iterationDepth > 0)
            {
                _orderedBuckets.TryGetValue(order, out var existingList);
                return TryQueueAddOperation(handler, order, existingList);
            }
            if (!_orderedBuckets.TryGetValue(order, out var list))
            {
                if (_inBucketListCapacity.HasValue)
                {
                    list = new IndexedList<T>(_keepInBucketItemOrderly, _inBucketListCapacity.Value);
                }
                else
                {
                    list = new IndexedList<T>(_keepInBucketItemOrderly);
                }
                _orderedBuckets.Add(order, list);
            }
            if (list.TryAdd(handler))
            {
                Count++;
                return true;
            }
            return false;
        }

        public bool TryRemove(T handler, int order = 0)
        {
            if (handler == null) return false;
            if (_iterationDepth > 0)
            {
                _orderedBuckets.TryGetValue(order, out var existingList);
                return TryQueueRemoveOperation(handler, order, existingList);
            }
            if (_orderedBuckets.TryGetValue(order, out var list))
            {
                if (list.TryRemove(handler))
                {
                    if (list.Count == 0 && _orderedBuckets.Count > MaxCachedSubscriptionsBucket)
                    {
                        _orderedBuckets.Remove(order);
                    }
                    Count--;
                    return true;
                }
            }
            return false;
        }

        public bool Contains(T handler, int order = 0)
        {
            if (_orderedBuckets.TryGetValue(order, out var list))
            {
                return list.Contains(handler);
            }
            return false;
        }

        public void Clear()
        {
            if (_iterationDepth > 0)
            {
                if (_pendingOperations == null)
                {
                    _pendingOperations = new List<AddRemoveOperation>();
                }
                _pendingOperations.Add(new AddRemoveOperation { IsClear = true });
                return;
            }
            _orderedBuckets.Clear();
            Count = 0;
        }

        public Enumerator GetEnumerator()
        {
            _iterationDepth++;
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        IEnumerator<KeyValuePair<int, IndexedList<T>>> IEnumerable<KeyValuePair<int, IndexedList<T>>>.GetEnumerator()
        {
            return GetEnumerator();
        }

        private void EndIteration()
        {
            if (--_iterationDepth == 0)
            {
                ApplyPendingOperations();
            }
        }

        public struct Enumerator : IEnumerator<KeyValuePair<int, IndexedList<T>>>
        {
            private SortedIndexedList<T> _owner;
            private SortedDictionary<int, IndexedList<T>>.Enumerator _enumerator;

            internal Enumerator(SortedIndexedList<T> owner)
            {
                _owner = owner;
                _enumerator = owner._orderedBuckets.GetEnumerator();
            }

            public KeyValuePair<int, IndexedList<T>> Current => _enumerator.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => _enumerator.MoveNext();
            public void Reset()
            {
                IEnumerator enumerator = _enumerator;
                enumerator.Reset();
                _enumerator = (SortedDictionary<int, IndexedList<T>>.Enumerator)enumerator;
            }

            public void Dispose()
            {
                if (_owner == null) return;
                _enumerator.Dispose();
                var owner = _owner;
                _owner = null;
                owner.EndIteration();
            }
        }

        // 等待处理的添加、移除或清空操作
        [StructLayout(LayoutKind.Auto)]
        private struct AddRemoveOperation
        {
            public bool IsAdd;
            public bool IsClear;
            public T Handler;
            public int Order;

            public AddRemoveOperation(bool isAdd, T handler, int order)
            {
                IsAdd = isAdd;
                IsClear = false;
                Handler = handler;
                Order = order;
            }
        }
    }
}