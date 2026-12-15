/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace PBBox.Core.Timing
{
    
    /// <summary>
    /// 提供可重入的ValueTask
    /// </summary>
    public readonly partial struct SlimTaskHandle<T>: IEnumerator
    {
        private readonly SlimTaskCompletionSource<T> _source;
        private readonly short _version;

        /// <summary>
        /// <para>返回一个ValueTask，第一次返回时是使用IValueTaskSource创建的valueTask。后续返回将使用TaskCompletionSource创建的valueTask来实现重入</para>
        /// <para>如果版本无效，将抛出InvalidOperationException</para>
        /// </summary>
        public ValueTask<T> ValueTask
        {
            get
            {
                if (_source.Version != _version)
                {
                    throw new InvalidOperationException("The task's version is invalid.");
                }
                return _source.GetValueTask();
            }
        }

        public ValueTask ValueTaskNonGeneric
        {
            get
            {
                if (_source.Version != _version)
                {
                    throw new InvalidOperationException("The task's version is invalid.");
                }
                return _source.GetValueTaskNonGeneric();
            }
        }
        
        /// <summary>
        /// 指示该任务是否未被发出过，为true时调用ValueTask将是第一次发出
        /// </summary>
        public bool IsFirstIssued => IsValid() && _source.IsFirstIssued;
        public object Current => null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValid()
        {
            return _source != null && _source.Version == _version;
        }

        /// <summary>
        /// 缓存当前任务的ValueTask结果，并返回自身。用于协程等情况方便获取可缓存的结果，返回的valueTask一定要消费
        /// </summary>
        public SlimTaskHandle<T> WaitForResult(out ValueTask<T> valueTask)
        {
            valueTask = ValueTask;
            return this;
        }

        public bool MoveNext()
        {
            return !_source.IsDone(_version);
        }

        public void Reset()
        {
            
        }

        public SlimTaskHandle(SlimTaskCompletionSource<T> source)
        {
            _source = source;
            _version = source.Version;
        }
    }
}