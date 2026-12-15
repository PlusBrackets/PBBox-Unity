/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using PBBox.Core.Events;

namespace PBBox.Core.Timing
{
    public sealed partial class ActionQueue2 : IDisposable
    {
        /*
        按顺序执行的事件队列
        涵盖旧事件队列的所有功能，但取消safetyChecker，外部自行cancel
        增加取消功能，支持整体取消，单事件取消。支持使用cancellation token，但需要等事件触发前判定，避免开销
        增加可选的每帧时间预算，限制每帧执行的事件总耗时
        //支持插入事件 //?待需要用时再考虑
        */
        //TODO 完善ProcessActions中的处理，双指针执行
        [System.Flags]
        public enum ExecuteMode
        {
            /// <summary>
            /// 自动执行，不保留action队列。
            /// </summary>
            Auto,
            /// <summary>
            /// 手动执行，不保留action队列。
            /// </summary>
            Manual,
            /// <summary>
            /// 手动执行，保留action队列。
            /// </summary>
            ManualAndKeepQueue,
        }

        private static long _nextEntryId = 0;
        private UpdateTiming _timing;
        private ExecuteMode _executeMode = ExecuteMode.Manual;
        private List<ActionEntry> _actions = new List<ActionEntry>();
        private ValueTask? _awaitingTask;
        private float _awaitingTaskCost;
        private bool _isDisposed;
        private SlimTaskCompletionSource<bool> _executionCompletionSource;

        private int _nextActionIndex;
        private float _frameCost = 100f;
        private CancellationToken _cancellationToken;
        private int _version;

        public int Version => _version;
        public bool IsDisposed => _isDisposed;
        public float FrameCost
        {
            get => _frameCost;
            set => _frameCost = value;
        }

        public SlimTaskHandle<bool> ExecutionHandle => _executionCompletionSource?.GetSlimTask() ?? default;

        public void Start(CancellationToken token, UpdateTiming timing = UpdateTiming.GameUpdate)
        {
            if (_isRegisterToUpdate)
            {
                //重入不影响
                Log.Error("ActionQueue is already started.", nameof(ActionQueue2), Log.PBBoxLoggerName);
            }
            _cancellationToken = token;
            _timing = timing;
            RegisterToUpdate(this, _timing);
        }

        public void Start(UpdateTiming timing = UpdateTiming.GameUpdate)
            => Start(CancellationToken.None, timing);

        public bool Remove(long id)
        {
            for (int i = 0; i < _actions.Count; i++)
            {
                if (_actions[i].Id == id)
                {
                    _actions[i] = ActionEntry.Empty;
                    return true;
                }
            }
            return false;
        }

        private void ProcessActions()
        {
            var cost = 0f;
            if (_cancellationToken.IsCancellationRequested)
            {
                FinishExecution(false);
                return;
            }
            if (_awaitingTask.HasValue)
            {
                if (!_awaitingTask.Value.IsCompleted)
                {
                    //继续等待
                    return;
                }
                try
                {
                    _awaitingTask.Value.GetAwaiter().GetResult();
                    cost += _awaitingTaskCost;
                    _awaitingTaskCost = 0;
                }
                finally
                {
                    _awaitingTask = null;
                }
            }

            while (_nextActionIndex < _actions.Count && cost < _frameCost)
            {
                if (_cancellationToken.IsCancellationRequested)
                {
                    FinishExecution(false);
                    return;
                }
                var entry = _actions[_nextActionIndex];
                _actions[_nextActionIndex] = ActionEntry.Empty;
                _nextActionIndex++;
                if (!entry.IsValid())
                {
                    continue;
                }
                cost += entry.Cost;
                if (entry.Action != null)
                {
                    // 若抛异常，会跳过该帧
                    entry.Action();
                }
                else if (entry.ActionAsync != null)
                {
                    var awaiting = entry.ActionAsync();
                    if (awaiting.IsCompleted)
                    {
                        // 可抛出异常
                        awaiting.GetAwaiter().GetResult();
                        continue;
                    }
                    _awaitingTask = awaiting;
                    _awaitingTaskCost = entry.Cost;
                    return;
                }
            }
            if (_nextActionIndex >= _actions.Count)
            {
                FinishExecution(true);
            }
        }

        private void FinishExecution(bool success)
        {
            _cancellationToken = CancellationToken.None;
            UnregisterFromUpdate(this);
            RemoveInvalidActions();
            _nextActionIndex = 0;
            _executionCompletionSource?.TrySetResult(success);
        }

        private void RemoveInvalidActions()
        {
            if (_actions == null)
            {
                return;
            }
            //双指针
            var writeIndex = 0;
            int count = _actions.Count;
            for (var readIndex = 0; readIndex < count; readIndex++)
            {
                if (_actions[readIndex].IsValid())
                {
                    if (writeIndex != readIndex)
                    {
                        _actions[writeIndex] = _actions[readIndex];
                        //_actions[readIndex] = ActionEntry.Empty;//省去设置为空
                        if (_nextActionIndex > writeIndex && _nextActionIndex <= readIndex)
                        {
                            // 如果_nextActionIndex在被移动的范围内，则更新为writeIndex
                            _nextActionIndex = writeIndex;
                        }
                    }
                    writeIndex++;
                }
            }
            if (writeIndex < count)
            {
                _actions.RemoveRange(writeIndex, count - writeIndex);
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }
            _cancellationToken = CancellationToken.None;
            _isDisposed = true;
            _actions = null;
            _executionCompletionSource?.TrySetResult(true);
        }
    }
}