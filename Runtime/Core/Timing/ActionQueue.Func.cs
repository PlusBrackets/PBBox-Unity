/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using PBBox.Core.Pooling;

namespace PBBox.Core.Timing
{
    public sealed partial class ActionQueue : IPoolReturnHandler
    {
        private static ObjectPool<ActionQueue> _sharedPool = ObjectPool.CreateGeneric<ActionQueue>(ObjectPool.DefaultPoolParams);

        private static long _nextEntryId = 0;

        /// <summary>
        /// 获取当前任务句柄，用于等待执行完成
        /// </summary>
        public SlimTaskHandle<bool> TaskHandle
        {
            get
            {
                if (!IsRunning)
                {
                    return default;
                }
                if (_executionCompletionSource == null)
                {
                    _executionCompletionSource = SlimTaskCompletionSource<bool>.Rent(true)
                        .SetOnResultConsumed(OnExecutionCompletionSourceConsumed);
                }
                return _executionCompletionSource.GetSlimTask();
            }
        }

        private void OnExecutionCompletionSourceConsumed(SlimTaskCompletionSource<bool> tcs)
        {
            if (tcs == _executionCompletionSource)
            {
                _executionCompletionSource = null;
            }
        }

        /// <summary>
        /// 从对象池中租用一个ActionQueue2实例，并设置是否在执行完成后自动归还到对象池
        /// </summary>
        /// <param name="autoReturnOnCompleted">是否自动归还，设置为true要注意引用的生命周期</param>
        /// <returns></returns>
        public static ActionQueue Rent(bool autoReturnOnCompleted)
        {
            var queue = _sharedPool.Rent();
            queue._isAutoReturnOnCompleted = autoReturnOnCompleted;
            return queue;
        }

        public static void Return(ActionQueue queue)
        {
            _sharedPool.Return(queue);
        }

        void IPoolReturnHandler.OnReturnToPool()
        {
            _isAutoReturnOnCompleted = false;
            StopAndClear();
            _mode = ExecuteMode.Default;
            _frameCostBudget = 100f;
            _frameTimeMsBudget = float.PositiveInfinity;
            _frameTimeCheckPrecision = 5;
            _version++;
        }

        private readonly struct ActionEntry
        {
            public readonly static ActionEntry Empty = new ActionEntry(0, null, null, 0);

            public readonly long Id;
            public readonly float Cost;
            public readonly Action Action;
            public readonly Func<ValueTask> ActionAsync;

            public ActionEntry(long id, Action action, Func<ValueTask> actionAsync, float cost)
            {
                Id = id;
                Action = action;
                ActionAsync = actionAsync;
                Cost = cost;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsValid()
            {
                return Action != null || ActionAsync != null;
            }
        }

        private ActionEntry CreateEntry(Action action, Func<ValueTask> actionAsync, float cost = 0)
        {
            unchecked
            {
                _nextEntryId++;
            }
            var entry = new ActionEntry(_nextEntryId, action, actionAsync, cost);
            return entry;
        }

        public ActionQueue Do(Action action, out long id, float cost = 0)
        {
            var entry = CreateEntry(action, null, cost);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue Do(Action action, float cost = 0)
            => Do(action, out _, cost);

        public ActionQueue DoAsync(Func<ValueTask> actionAsync, out long id, float cost = 0)
        {
            var entry = CreateEntry(null, actionAsync, cost);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue DoAsync(Func<ValueTask> actionAsync, float cost = 0)
            => DoAsync(actionAsync, out _, cost);

        public ActionQueue Delay(float delay, out long id, Clocks.ClockType clockType = Clocks.ClockType.GameTime)
        {
            var entry = CreateEntry(null, () => Schedule.Delay(delay, clockType).ValueTaskNonGeneric, 0);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue Delay(float delay, Clocks.ClockType clockType = Clocks.ClockType.GameTime)
            => Delay(delay, out _, clockType);

        public ActionQueue Until(Func<bool> condition, out long id, float cost = 0f)
        {
            var entry = CreateEntry(null, () => Schedule.Until(condition).ValueTaskNonGeneric, cost);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue Until(Func<bool> condition, float cost = 0f)
            => Until(condition, out _, cost);

        public List<long> GetPendingActionIds(List<long> validIds)
        {
            if (validIds == null)
            {
                validIds = new List<long>();
            }
            validIds.Clear();
            for (int i = 0; i < _actions.Count; i++)
            {
                if (_actions[i].IsValid())
                {
                    validIds.Add(_actions[i].Id);
                }
            }
            return validIds;
        }

        public int GetPendingActionCount()
        {
            return _actions.Count - _invalidActionCount;
        }

        public bool Remove(long id)
        {
            if (_isRegisteredToUpdate)
            {
                // 如果正在更新，直接标记为空，等待下一帧清理
                for (int i = 0; i < _actions.Count; i++)
                {
                    if (_actions[i].Id == id && _actions[i].IsValid())
                    {
                        _actions[i] = ActionEntry.Empty;
                        _invalidActionCount++;
                        return true;
                    }
                }
                if (_invalidActionCount > _actions.Count * 0.367f)
                {
                    RemoveInvalidActions();
                }
            }
            else
            {
                for (int i = 0; i < _actions.Count; i++)
                {
                    if (_actions[i].Id == id && _actions[i].IsValid())
                    {
                        _actions.RemoveAt(i);
                        return true;
                    }
                }
            }
            return false;
        }
    }
}