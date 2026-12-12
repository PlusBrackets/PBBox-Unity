/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Runtime.CompilerServices;

#if UNITY_5_3_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PBBox.Core.Timing
{

    public interface IClock
    {
        double Now { get; }
    }

    public interface IDeltaClock : IClock
    {
        double Previous { get; }
        double Delta { get; }
    }

    public interface IUpdatableClock
    {
        /// <summary>
        /// 当时钟的时间被更新时触发，参数为新的时间和时间增量。
        /// </summary>
        event Action<double, double> OnTimeUpdated;

        void Update(double newTime);
    }

    /// <summary>
    /// 基础的时钟，允许用户手动设置和推进时间。
    /// </summary>
    public sealed class Clock : IClock, IDeltaClock, IUpdatableClock
    {
        private double _previous;
        private double _now;
        private double _delta;

        /// <summary>
        /// 上一次更新时间。
        /// </summary>
        public double Previous => _previous;
        public double Now => _now;
        /// <summary>
        /// 间隔时间，即当前时间与上一次更新时间的差值。
        /// </summary>
        public double Delta => _delta;
        /// <summary>
        /// 当时钟的时间被更新时触发，参数为新的时间和时间增量。
        /// </summary>
        public event Action<double, double> OnTimeUpdated;

        public Clock(double initialTime = 0)
        {
            _now = initialTime;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update(double newTime)
        {
            _previous = _now;
            _now = newTime;
            _delta = _now - _previous;
            OnTimeUpdated?.Invoke(_now, _delta);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Advance(double delta)
        {
            _previous = _now;
            _now += delta;
            _delta = delta;
            OnTimeUpdated?.Invoke(_now, delta);
        }
    }
    
    /// <summary>
    /// 一个Now始终为0的时钟
    /// </summary>
    internal sealed class ZeroClock : IClock
    {
        public double Now => 0;

        internal ZeroClock() { }
    }

    internal sealed partial class StopwatchClock : IClock
    {
#if UNITY_5_3_OR_NEWER
        [AutoStaticsCleanup]
#endif
        private static System.Diagnostics.Stopwatch _stopwatch = System.Diagnostics.Stopwatch.StartNew();

        public double Now => _stopwatch.Elapsed.TotalSeconds;

        internal StopwatchClock() { }
    }

    /// <summary>
    /// 基于系统时间的时钟实例，返回当前的UTC时间。
    /// </summary>
    internal sealed class DateTimeClock : IClock
    {
        public double Now => DateTime.UtcNow.Subtract(DateTime.UnixEpoch).TotalSeconds;

        internal DateTimeClock() { }
    }
}