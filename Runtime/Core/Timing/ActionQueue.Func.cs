/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using PBBox.Core.Pooling;

namespace PBBox.Core.Timing
{
    public sealed partial class ActionQueue2:IPoolReturnHandler
    {
        private static ObjectPool<ActionQueue2> _sharedPool = ObjectPool.CreateGeneric<ActionQueue2>();

        private ObjectPool<ActionQueue2> _pool;

        public static ActionQueue2 Rent(bool autoReturnOnCompleted)
        {
            var queue = _sharedPool.Rent();
            if (autoReturnOnCompleted)
            {
                queue._pool = _sharedPool;
            }
            return queue;
        }

        public static void Return(ActionQueue2 queue)
        {
            _sharedPool.Return(queue);
        }

        void IPoolReturnHandler.OnReturnToPool()
        {
            _version++;
        }

        private readonly struct ActionEntry
        {
            public readonly static ActionEntry Empty = new ActionEntry(0, null, null, 0);

            public readonly long Id;
            public readonly Action Action;
            public readonly Func<ValueTask> ActionAsync;
            public readonly float Cost;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsValid()
            {
                return Action != null || ActionAsync != null;
            }

            public ActionEntry(long id, Action action, Func<ValueTask> actionAsync, float cost)
            {
                Id = id;
                Action = action;
                ActionAsync = actionAsync;
                Cost = cost;
            }

        }

        private ActionEntry CreateEntry(Action action, Func<ValueTask> actionAsync, float cost = 0)
        {
            var entry = new ActionEntry(_nextEntryId, action, actionAsync, cost);
            unchecked
            {
                _nextEntryId++;
            }            
            return entry;
        }

        public ActionQueue2 Do(Action action, out long id, float cost = 0)
        {
            var entry = CreateEntry(action, null, cost);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue2 Do(Action action, float cost = 0)
            => Do(action, out _, cost);

        public ActionQueue2 Do(Func<ValueTask> actionAsync, out long id, float cost = 0)
        {
            var entry = CreateEntry(null, actionAsync, cost);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue2 Do(Func<ValueTask> actionAsync, float cost = 0)
            => Do(actionAsync, out _, cost);

        public ActionQueue2 Delay(float delay, out long id, Clocks.ClockType clockType = Clocks.ClockType.GameTime)
        {
            var entry = CreateEntry(null, () => Schedule.Delay(delay, clockType).ValueTaskNonGeneric, 0);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue2 Delay(float delay, Clocks.ClockType clockType = Clocks.ClockType.GameTime)
            => Delay(delay, out _, clockType);

        public ActionQueue2 Until(Func<bool> condition, out long id, float cost = 0f)
        {
            var entry = CreateEntry(null, () => Schedule.Until(condition).ValueTaskNonGeneric, cost);
            id = entry.Id;
            _actions.Add(entry);
            return this;
        }

        public ActionQueue2 Until(Func<bool> condition, float cost = 0f)
            => Until(condition, out _, cost);

    }
}