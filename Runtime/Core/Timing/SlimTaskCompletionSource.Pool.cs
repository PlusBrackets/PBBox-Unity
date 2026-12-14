/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using PBBox.Core.Pooling;

namespace PBBox.Core.Timing
{
    /// <summary>
    /// 对ValueTaskCompletionSource对象进行池化管理。
    /// </summary>
    internal sealed class SlimTaskCompletionSourcePool<T> : IObjectPool<SlimTaskCompletionSource<T>>, ITimeoutCleanupPool
    {
        private int _linkedCount = 0;
        private SlimTaskCompletionSource<T> _linkedHead;
        private int _unusedCount = 0;
        private double _lastUnusedTime = double.PositiveInfinity;
        private readonly Clock _clock = Clocks.StopwatchCached as Clock;

        public bool IsDisposed { get; private set; }
        public int Count => _linkedCount;

        public IClock Clock => _clock;
        public float IdleTimeout => 600f;
        bool ITimeoutCleanupPool.IsRegisteredAutoClearn { get; set; } = false;

        public void Clear()
        {
            _linkedHead = null;
            _linkedCount = 0;
            _unusedCount = 0;
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            Clear();
            ObjectPool.UnregisterAutoClearExpried(this);
        }

        public int PreCreate(int count)
        {
            for(int i = 0; i< count; i++)
            {
                var instance = new SlimTaskCompletionSource<T>();
                Return(instance);
            }
            return Count;
        }

        public SlimTaskCompletionSource<T> Rent()
        {
            if (_linkedHead != null)
            {
                var instance = _linkedHead;
                _linkedHead = _linkedHead.Next;
                instance.Next = null;
                _linkedCount--;
                if (_linkedCount < _unusedCount)
                {
                    // 当链表长度小于未使用计数时，更新未使用计数为当前链表长度
                    _unusedCount = _linkedCount;
                    // 并更新超时时间
                    _lastUnusedTime = _clock.Now;
                }
                return instance;
            }
            return new SlimTaskCompletionSource<T>();
        }
        
        public bool Return(SlimTaskCompletionSource<T> obj)
        {
            obj.Next = _linkedHead;
            _linkedHead = obj;
            _linkedCount++;
            if(_unusedCount == 0 && _linkedCount > 64)
            {
                _unusedCount = _linkedCount;
                // 并更新超时时间
                _lastUnusedTime = _clock.Now - IdleTimeout * 0.5;
            }
            return true;
        }

        public bool Return(object obj)
        {
            if (obj is SlimTaskCompletionSource<T> instance)
            {
                return Return(instance);
            }
            return false;
        }

        public int ClearExpired(int maxDestroyCount = int.MaxValue)
        {
            int destroyedCount = 0;
            if(_unusedCount == 0 || _clock.Now - _lastUnusedTime < IdleTimeout)
            {
                return 0;
            }
            _unusedCount = Math.Min(_unusedCount, maxDestroyCount > 0 ? maxDestroyCount : int.MaxValue);
            for (; _unusedCount > 0 && _linkedHead != null; _unusedCount--)
            {
                _linkedHead = _linkedHead.Next;
                _linkedCount--;
                destroyedCount++;
            }
            _unusedCount = _linkedCount;
            return destroyedCount;
        }
    }

}