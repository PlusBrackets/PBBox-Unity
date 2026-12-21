/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace PBBox.Core.Timing
{
    /*
    按顺序执行的事件队列
    增加取消功能，支持整体取消，单事件取消。支持使用cancellation token，但需要等事件触发前判定，避免注册事件开销
    在默认处于order=5的update事件中执行
    增加可选的每帧时间预算，限制每帧执行的事件总耗时，但若action本身开销较小，反而会额外增加Stopwatch.GetTimestamp的开销
    */
    /// <summary>
    /// 按顺序执行的事件队列，支持取消和每帧时间预算
    /// </summary>
    public sealed partial class ActionQueue : IDisposable
    {
        public enum ExecuteMode
        {
            /// <summary>
            /// 默认模式，按顺序执行事件并移除已执行的事件，执行完成后自动停止
            /// </summary>
            Default,
            /// <summary>
            /// 手动停止模式，逻辑和Default一样，但执行完成后需要手动调用Stop方法
            /// </summary>
            ManualStop,
            /// <summary>
            /// 保留已执行的事件，不会自动移除，执行完毕后自动停止
            /// </summary>
            KeepAction,
            /// <summary>
            /// 循环模式，执行完成后重新从头开始执行事件队列，需要小心全action为非异步且cost为0时可能导致死循环
            /// </summary>
            Loop
        }

        private List<ActionEntry> _actions = new List<ActionEntry>();
        private UpdateTiming _timing;
        private ExecuteMode _mode;
        private Action<ActionQueue> _onCompleted;
        private Action<Exception> _onActionException;
        // 该次执行的取消令牌
        private CancellationToken _cancellationToken;

        private ValueTask? _awaitingTask;
        private float _awaitingTaskCost;
        private int _nextActionIndex;
        private long? _currentActionId;
        // 已被设置为空的ActionEntry数，用于优化移除操作
        private int _invalidActionCount = 0;
        private float _frameCostBudget = 100f;
        private float _frameTimeMsBudget = float.PositiveInfinity;
        // 每帧时间检查的精度，表示每隔多少个动作检查一次时间
        private int _frameTimeCheckPrecision = 5;

        private int _version;
        private bool _isDisposed;
        // 是否在执行完成后自动归还到对象池
        private bool _isAutoReturnOnCompleted = false;
        private SlimTaskCompletionSource<bool> _executionCompletionSource;

        public ExecuteMode Mode => _mode;
        public bool IsRunning => _isRegisteredToUpdate;
        public long? CurrentActionId => _currentActionId;
        public int Version => _version;
        public bool IsDisposed => _isDisposed;
        public float FrameCost => _frameCostBudget;
        public float FrameTimeMsBudget => _frameTimeMsBudget;
        public int FrameTimeCheckPrecision => _frameTimeCheckPrecision;

        public ActionQueue SetMode(ExecuteMode mode)
        {
            if (_isRegisteredToUpdate)
            {
                throw new InvalidOperationException("Cannot change mode while ActionQueue is running.");
            }
            _mode = mode;
            return this;
        }

        /// <summary>
        /// 设置每帧的成本预算和时间预算
        /// </summary>
        /// <param name="frameCost">默认初始值为100f</param>
        /// <param name="frameTimeMsBudget">毫秒预算，超过1000f不生效。若action本身的开销不大，设置该预算可能会导致性能下降(需要额外访问系统时间)</param>
        /// <param name="frameTimeCheckPrecision">每隔多少个动作检查一次时间，默认值为5</param>
        /// <returns></returns>
        public ActionQueue SetFrameCostBudge(float frameCost, float frameTimeMsBudget = float.PositiveInfinity, int frameTimeCheckPrecision = 5)
        {
            _frameCostBudget = frameCost;
            _frameTimeMsBudget = frameTimeMsBudget;
            _frameTimeCheckPrecision = frameTimeCheckPrecision;
            if (_frameTimeMsBudget < 0f)
            {
                _frameTimeMsBudget = float.PositiveInfinity;
            }
            return this;
        }

        public ActionQueue Start(CancellationToken token, UpdateTiming timing = UpdateTiming.GameUpdate, Action<ActionQueue> onCompleted = null, Action<Exception> onActioneException = null)
        {
            if (_isRegisteredToUpdate)
            {
                //重入不影响
                Log.Error("ActionQueue is already started.", nameof(ActionQueue), Log.PBBoxLoggerName);
                return this;
            }
            _nextActionIndex = 0;
            _cancellationToken = token;
            _timing = timing;
            _onCompleted = onCompleted;
            _onActionException = onActioneException;
            RegisterToUpdate(this, _timing);
            return this;
        }

        public ActionQueue Start(UpdateTiming timing = UpdateTiming.GameUpdate, Action<ActionQueue> onCompleted = null, Action<Exception> onActioneException = null)
            => Start(CancellationToken.None, timing, onCompleted, onActioneException);

        /// <summary>
        /// 停止ActionQueue的执行，但不会清空未执行的动作。
        /// </summary>
        public void Stop()
        {
            if (!_isRegisteredToUpdate)
            {
                return;
            }
            FinishExecution(false);
        }

        /// <summary>
        /// 清空所有待执行的动作，并停止ActionQueue的执行
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void StopAndClear()
        {
            _actions.Clear();
            _nextActionIndex = 0;
            _invalidActionCount = 0;
            FinishExecution(false);
        }

        private static async ValueTask ConsumeAwaitingTask(ValueTask task)
        {
            await task;
        }

        private void FinishExecution(bool success)
        {
            UnregisterFromUpdate(this);
            RemoveInvalidActions();
            _cancellationToken = CancellationToken.None;
            _nextActionIndex = 0;
            var _tcs = _executionCompletionSource;
            _executionCompletionSource = null;
            var onCompleted = _onCompleted;
            _onCompleted = null;
            _onActionException = null;
            _currentActionId = null;
            if (_awaitingTask.HasValue)
            {
                var awaitingTask = _awaitingTask.Value;
                _awaitingTask = null;
                try
                {
                    // 继续执行等待的任务保证消费
                    ConsumeAwaitingTask(awaitingTask).FireAndForget(null);
                }
                catch (Exception ex)
                {
                    Log.Error($"Exception occurred while consuming awaiting task: {ex}", nameof(ActionQueue), Log.PBBoxLoggerName);
                }
            }
            _tcs?.TrySetResult(success);
            try
            {
                onCompleted?.Invoke(this);
            }
            catch(Exception ex)
            {
                Log.Error($"Exception occurred in onCompleted callback: {ex}", nameof(ActionQueue), Log.PBBoxLoggerName);
            }
            finally
            {
                if (_isAutoReturnOnCompleted)
                {
                    ActionQueue.Return(this);
                }
            }
        }

        private void HandleException(Exception ex)
        {
            if (_onActionException == null)
            {
                Log.Error($"Exception occurred: {ex}", nameof(ActionQueue), Log.PBBoxLoggerName);
                return;
            }
            _onActionException.Invoke(ex);
        }

        private void ProcessActions()
        {
            // 每帧执行的成本和时间预算
            long timeTickBudget = long.MaxValue;
            float cost = 0f;
            long startTicks = 0;
            long elapsedTicks = 0;
            int actionsSinceLastTimeCheck = 0;
            if (_frameTimeMsBudget < 1000f)
            {
                timeTickBudget = (long)(_frameTimeMsBudget * Stopwatch.Frequency * 0.001);
                startTicks = Stopwatch.GetTimestamp();
            }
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
                }
                catch (Exception ex)
                {
                    HandleException(ex);
                }
                _awaitingTask = null;
                cost += _awaitingTaskCost;
                _awaitingTaskCost = 0;
                actionsSinceLastTimeCheck++;
                // 每处理一定数量的动作后，检查时间预算是否已用尽
                if (_frameTimeMsBudget < 1000f && actionsSinceLastTimeCheck >= _frameTimeCheckPrecision)
                {
                    elapsedTicks = Stopwatch.GetTimestamp() - startTicks;
                    actionsSinceLastTimeCheck = 0;
                }
            }
            while (_nextActionIndex < _actions.Count && cost < _frameCostBudget && elapsedTicks < timeTickBudget)
            {
                if (_cancellationToken.IsCancellationRequested)
                {
                    FinishExecution(false);
                    return;
                }
                var entry = _actions[_nextActionIndex];
                if (_mode != ExecuteMode.KeepAction && _mode != ExecuteMode.Loop)
                {
                    _actions[_nextActionIndex] = ActionEntry.Empty;
                    _invalidActionCount++;
                }
                _nextActionIndex++;
                if(_mode == ExecuteMode.Loop && _nextActionIndex >= _actions.Count)
                {
                    _nextActionIndex = 0;
                }
                if (!entry.IsValid())
                {
                    continue;
                }
                cost += entry.Cost;
                _currentActionId = entry.Id;
                if (entry.Action != null)
                {
                    try
                    {
                        entry.Action();
                    }
                    catch (Exception ex)
                    {
                        HandleException(ex);
                    }
                }
                else if (entry.ActionAsync != null)
                {
                    try
                    {
                        var awaiting = entry.ActionAsync();
                        if (awaiting.IsCompleted)
                        {
                            awaiting.GetAwaiter().GetResult();
                        }
                        else
                        {
                            _awaitingTask = awaiting;
                            _awaitingTaskCost = entry.Cost;
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        HandleException(ex);
                    }
                }
                actionsSinceLastTimeCheck++;
                if (_frameTimeMsBudget < 1000f && actionsSinceLastTimeCheck >= _frameTimeCheckPrecision)
                {
                    elapsedTicks = Stopwatch.GetTimestamp() - startTicks;
                    actionsSinceLastTimeCheck = 0;
                }
            }
            if (_nextActionIndex >= _actions.Count && !_awaitingTask.HasValue && _mode != ExecuteMode.ManualStop)
            {
                FinishExecution(true);
            }
            else if (_invalidActionCount > _actions.Count * 0.367f)
            {
                RemoveInvalidActions();
            }
        }

        private void RemoveInvalidActions()
        {
            if (_actions == null || _actions.Count == 0)
            {
                _nextActionIndex = 0;
                _invalidActionCount = 0;
                return;
            }
            if (_invalidActionCount == 0)
            {
                return;
            }
            if (_invalidActionCount == _actions.Count)
            {
                _actions.Clear();
                _nextActionIndex = 0;
                _invalidActionCount = 0;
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
            _invalidActionCount = 0;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }
            Stop();
            _version++;
            _isDisposed = true;
            _actions = null;
        }
    }
}