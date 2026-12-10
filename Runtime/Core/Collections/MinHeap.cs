///*--------------------------------------------------------
//// Copyright (c) 2016-2026 PlusBrackets
//// SPDX-License-Identifier: MIT
// --------------------------------------------------------*/
//using System;
//using System.Collections.Generic;
//using System.Runtime.CompilerServices;
//
//namespace PBBox.Core.Collections
//{
//    //? 等unity支持core clr后可有用PriorityQueue代替，使用SrotedSet可代替，打包后性能甚至更好
//    /// <summary>
//    /// 泛型最小二叉堆（数组实现的隐式完全二叉树）。
//    /// 非线程安全。适用于"插入任意元素、反复取出当前最小值"的场景。
//    /// </summary>
//    public class MinHeap<T>
//    {
//        private T[] _items;
//        private int _count;
//        private readonly IComparer<T> _comparer;
//
//        public int Count => _count;
//        public bool IsEmpty => _count == 0;
//
//        public MinHeap() : this(0, (IComparer<T>)null) { }
//
//        public MinHeap(int capacity) : this(capacity, (IComparer<T>)null) { }
//
//        public MinHeap(IComparer<T> comparer) : this(0, comparer) { }
//
//        /// <summary>用 lambda 作为比较器，例如 new MinHeap&lt;Enemy&gt;((a, b) =&gt; a.Hp.CompareTo(b.Hp))</summary>
//        public MinHeap(Comparison<T> comparison)
//            : this(0, comparison == null ? null : Comparer<T>.Create(comparison)) { }
//
//        public MinHeap(int capacity, IComparer<T> comparer)
//        {
//            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
//            _items = capacity == 0 ? Array.Empty<T>() : new T[capacity];
//            _comparer = comparer ?? Comparer<T>.Default;
//        }
//
//        /// <summary>批量构建，O(n)（Floyd 建堆），比逐个 Push 的 O(n log n) 更快。</summary>
//        public MinHeap(IEnumerable<T> items, IComparer<T> comparer = null)
//        {
//            if (items == null) throw new ArgumentNullException(nameof(items));
//            _comparer = comparer ?? Comparer<T>.Default;
//
//            var list = new List<T>(items);
//            _items = list.ToArray();
//            _count = _items.Length;
//
//            // 从最后一个非叶子节点开始向下调整
//            for (int i = (_count >> 1) - 1; i >= 0; i--)
//                SiftDown(i);
//        }
//
//        public void Push(T item)
//        {
//            if (_count == _items.Length)
//                Grow();
//            _items[_count] = item;
//            SiftUp(_count);
//            _count++;
//        }
//
//        /// <summary>查看最小值，O(1)。堆为空时抛异常。</summary>
//        public T Peek()
//        {
//            if (_count == 0) throw new InvalidOperationException("堆为空。");
//            return _items[0];
//        }
//
//        public bool TryPeek(out T item)
//        {
//            if (_count == 0) { item = default(T); return false; }
//            item = _items[0];
//            return true;
//        }
//
//        /// <summary>取出并移除最小值，O(log n)。堆为空时抛异常。</summary>
//        public T Pop()
//        {
//            if (_count == 0) throw new InvalidOperationException("堆为空。");
//
//            T result = _items[0];
//            _count--;
//            if (_count > 0)
//            {
//                _items[0] = _items[_count];
//                SiftDown(0);
//            }
//            _items[_count] = default(T); // 释放引用，避免内存滞留
//            return result;
//        }
//
//        public bool TryPop(out T item)
//        {
//            if (_count == 0) { item = default(T); return false; }
//            item = Pop();
//            return true;
//        }
//
//        public void Clear()
//        {
//            Array.Clear(_items, 0, _count);
//            _count = 0;
//        }
//
//        private void Grow()
//        {
//            int newCapacity = _items.Length == 0 ? 4 : _items.Length * 2;
//            Array.Resize(ref _items, newCapacity);
//        }
//
//        /// <summary>把 index 处的元素向上调整到正确位置。</summary>
//        private void SiftUp(int index)
//        {
//            T item = _items[index];
//            while (index > 0)
//            {
//                int parent = (index - 1) >> 1;
//                if (_comparer.Compare(item, _items[parent]) >= 0) break;
//                _items[index] = _items[parent];
//                index = parent;
//            }
//            _items[index] = item;
//        }
//
//        /// <summary>把 index 处的元素向下调整到正确位置。</summary>
//        private void SiftDown(int index)
//        {
//            T item = _items[index];
//            int half = _count >> 1; // 叶子节点无需下沉
//            while (index < half)
//            {
//                int child = (index << 1) + 1; // 左子
//                int right = child + 1;
//                if (right < _count && _comparer.Compare(_items[right], _items[child]) < 0)
//                    child = right; // 选较小的子节点
//                if (_comparer.Compare(_items[child], item) >= 0) break;
//                _items[index] = _items[child];
//                index = child;
//            }
//            _items[index] = item;
//        }
//
//        [MethodImpl(MethodImplOptions.AggressiveInlining)]
//        public ReadOnlySpan<T> AsSpan()
//        {
//            return new ReadOnlySpan<T>(_items, 0, _count);
//        }
//    }
//}