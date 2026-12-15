/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace PBBox.Core.Timing
{

    public partial struct ScheduleHandle : IDisposable
    {
        private ScheduleTaskBase _item;
        private readonly int _version;

        public bool IsValid => _item != null && _item.Version == _version;
        public bool IsDone => _item == null || _item.Version != _version;

        internal ScheduleHandle(ScheduleTaskBase item)
        {
            _item = item;
            _version = item.Version;
        }

        public ValueTask<bool> ValueTask
            => IsValid ? _item.GetSlimTaskHandle().ValueTask : throw new InvalidOperationException("Handle is not valid.");

        public ValueTask ValueTaskNonGeneric
            => IsValid ? _item.GetSlimTaskHandle().ValueTaskNonGeneric : throw new InvalidOperationException("Handle is not valid.");

        public SlimTaskHandle<bool> TaskHandle
            => IsValid ? _item.GetSlimTaskHandle() : throw new InvalidOperationException("Handle is not valid.");

        /// <summary>
        /// 取消等待直接调用任务并释放资源
        /// </summary>
        public void DisposeAndInvoke()
        {
            if (IsValid)
            {
                try
                {
                    _item.InvokeAndReturnCost();
                }
                finally
                {
                    Dispose();
                    _item = null;
                }
            }
            _item = null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose()
        {
            if (_item != null && _item.Version == _version)
            {
                _item.Release();
            }
            _item = null;
        }

    }
}