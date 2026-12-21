/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PBBox.Core.Collections
{
    /// <summary>
    /// <para>带索引优化的列表，当元素数量超过一定阈值时，会自动维护索引以加快查找速度和删除速度，同时支持有序和无序两种模式。</para>
    /// <para>平衡遍历，添加和删除操作以及查找的性能，自动优化前开销和List相近，开始优化后会提高内存占用(使用字典维护索引);</para>
    /// <para>当keepOrderly为true时，列表会保持添加顺序，删除操作会使用墓碑法延迟压缩。</para>
    /// <para>当keepOrderly为false时，删除操作会直接用最后一个元素覆盖被删除元素的位置。</para>
    /// <para>不能重复添加同一个元素，元素不能为null</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public sealed class IndexedList<T> :ICollection<T>,IEnumerable<T> where T : class
    {
        /// <summary>
        /// 列表Count超过该值时开始优化
        /// </summary>
        private const int OPTIMIZE_THRESHOLD = 64;
        /// <summary>
        /// 当列表中有效元素占比低于该值时进行压缩
        /// </summary>
        private const float INVALID_REMOVE_THRESHOLD = 0.6f;

        private readonly List<T> _items;
        private Dictionary<T, int> _indexMap = null;
        private readonly bool _keepOrderly;

        /// <summary>
        /// 列表顺序是否保持Add的顺序，影响移除逻辑，保持顺序时移除使用墓碑法，否则使用swap-remove
        /// </summary>
        public bool IsKeepOrderly => _keepOrderly;
        /// <summary>
        /// 当前有效元素数量
        /// </summary>
        public int Count { get; private set; } = 0;
        public int Capacity => _items.Capacity;
        /// <summary>
        /// 列表的实际容量，包括已删除的元素
        /// </summary>
        public int RawCount => _items.Count;
        /// <summary>
        /// 原始列表，包含所有元素，包括已删除的元素(已设置为null)，不要对它进行修改。使用 RawItems 进行for循环遍历可提高遍历性能
        /// </summary>
        public List<T> RawItems => _items;

        public bool IsReadOnly => false;

        public IndexedList(bool keepOrderly = true)
        {
            _items = new List<T>();
            _keepOrderly = keepOrderly;
        }

        public IndexedList(bool keepOrderly, int capacity)
        {
            _items = new List<T>(capacity);
            _keepOrderly = keepOrderly;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void TryInitOptimize()
        {
            if (_items.Count >= OPTIMIZE_THRESHOLD && _indexMap == null)
            {
                if(_items.Count != Count)
                {
                    RemoveInvalidItemsWithIndexMap();
                }
                _indexMap = new Dictionary<T, int>(_items.Count);
                for (int i = 0; i < _items.Count; i++)
                {
                    _indexMap[_items[i]] = i;
                }
            }
        }

        /// <summary>
        /// 压缩列表，移除已删除的元素并更新索引映射
        /// </summary>
        public void RemoveInvalidItems()
        {
            if (Count == _items.Count)
            {
                return;
            }
            if (_indexMap == null)
            {
                RemoveInvalidItemsNoIndexMap();
            }
            else
            {
                RemoveInvalidItemsWithIndexMap();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool RemoveInvalidItemsIfNeeded()
        {
            if (Count < INVALID_REMOVE_THRESHOLD * _items.Count)
            {
                RemoveInvalidItems();
                return true;
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RemoveInvalidItemsNoIndexMap()
        {
            int wirteIndex = 0;// 新的有效元素索引(空位索引)
            var count = _items.Count;
            for (int readIndex = 0; readIndex < count; readIndex++)
            {
                if (_items[readIndex] != null)
                {
                    if (readIndex != wirteIndex)
                    {
                        _items[wirteIndex] = _items[readIndex];
                    }
                    wirteIndex++;
                }
            }
            _items.RemoveRange(wirteIndex, _items.Count - wirteIndex);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RemoveInvalidItemsWithIndexMap()
        {
            int wirteIndex = 0;// 新的有效元素索引(空位索引)
            var count = _items.Count;
            for (int readIndex = 0; readIndex < count; readIndex++)
            {
                if (_items[readIndex] != null)
                {
                    if (readIndex != wirteIndex)
                    {
                        _items[wirteIndex] = _items[readIndex];
                        _indexMap[_items[readIndex]] = wirteIndex;
                    }
                    wirteIndex++;
                }
            }
            _items.RemoveRange(wirteIndex, _items.Count - wirteIndex);
        }

        /// <summary>
        /// 尝试添加元素到列表，如果元素为null或已存在则返回false，否则返回true
        /// </summary>
        public bool TryAdd(T item)
        {
            if (item == null)
            {
                return false;
            }
            if (_indexMap != null)
            {
                //已开始优化，使用索引映射添加
                if (_indexMap.TryAdd(item, _items.Count))
                {
                    _items.Add(item);
                    Count++;
                    return true;
                }
            }
            else
            {
                //未开始优化，使用列表检查添加
                if (!_items.Contains(item))
                {
                    _items.Add(item);
                    Count++;
                    TryInitOptimize();
                    return true;
                }
            }
            return false;
        }


        /// <summary>
        /// 添加元素到列表，不允许添加重复item，但未开始优化时不会检查重复。如果添加已存在的item，在开始优化后会报错
        /// </summary>
        public void Add(T item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }
            if (_indexMap != null)
            {
                //已开始优化，使用索引映射添加
                _indexMap.Add(item, _items.Count);
                _items.Add(item);
                Count++;
            }
            else
            {
                _items.Add(item);
                Count++;
                TryInitOptimize();
            }
        }

        /// <summary>
        /// 尝试从列表中移除指定元素
        /// </summary>
        /// <param name="tryRemoveInvalidItems">是否尝试移除无效元素，当列表中存在超过预定值的墓碑元素时会触发压缩操作</param>
        /// <returns></returns>
        public bool Remove(T item, bool tryRemoveInvalidItems)
        {
            if (item == null)
            {
                return false;
            }
            if (_indexMap != null)
            {
                //已开始优化，使用索引映射快速删除
                if (_indexMap.Remove(item, out int index))
                {
                    RemoveListInternal(index, tryRemoveInvalidItems);
                    return true;
                }
            }
            else
            {
                //未开始优化，使用列表检查删除(墓碑法方便遍历中删除)
                int index = _items.LastIndexOf(item);
                if (index >= 0)
                {
                    RemoveListInternal(index, tryRemoveInvalidItems);
                    return true;
                }
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Remove(T item)
        {
            return Remove(item, true);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RemoveListInternal(int index, bool autoRemoveInvalidItems)
        {
            if (_keepOrderly)
            {
                //使用墓碑法
                _items[index] = null;
                Count--;
                //当当前有效元素占比低于一定阈值时，进行压缩
                if (autoRemoveInvalidItems && Count < INVALID_REMOVE_THRESHOLD * _items.Count)
                {
                    RemoveInvalidItems();
                }
            }
            else
            {
                //不保持顺序，直接用最后一个元素覆盖被删除元素的位置
                int lastIndex = _items.Count - 1;
                if (index != lastIndex)
                {
                    T lastItem = _items[lastIndex];
                    _items[index] = lastItem;
                    _indexMap[lastItem] = index;
                }
                _items.RemoveAt(lastIndex);
                Count--;
            }
        }

        public bool Contains(T item)
        {
            if (item == null)
            {
                return false;
            }
            if (_indexMap != null)
            {
                return _indexMap.ContainsKey(item);
            }
            else
            {
                return _items.Contains(item);
            }
        }

        public void Clear()
        {
            _items.Clear();
            _indexMap?.Clear();
            _indexMap = null;
            Count = 0;
        }

        public Enumerator GetEnumerator()
        {
            return new Enumerator(_items);
        }

        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            return GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        void ICollection<T>.CopyTo(T[] array, int arrayIndex)
        {
            _items.CopyTo(array, arrayIndex);
        }

        [StructLayout(LayoutKind.Auto)]
        public struct Enumerator : IEnumerator<T>, IEnumerator
        {
            public T Current => _curValue;
            object IEnumerator.Current => _curValue;
            private T _curValue;
            private int _curIndex;
            private List<T> _items;
            private int _count;

            public Enumerator(List<T> items)
            {
                _items = items;
                _curIndex = 0;
                _curValue = null;
                _count = items.Count;
            }

            public void Dispose()
            {
                _curValue = null;
                _curIndex = 0;
                _items = null;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool MoveNext()
            {
                if (_curIndex < _count)
                {
                    _curValue = _items[_curIndex];
                    _curIndex++;
                    if (_curValue == null)
                    {
                        return MoveNext();
                    }
                    return true;
                }
                return false;
            }
            
            public void Reset()
            {
                _curIndex = 0;
                _curValue = null;
            }
        }
    }
}