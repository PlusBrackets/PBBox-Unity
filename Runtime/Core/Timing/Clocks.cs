/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using PBBox.Core.Events;

namespace PBBox.Core.Timing
{
    /// <summary>
    /// 提供各种时钟实例的静态类
    /// </summary>
    public static partial class Clocks
    {
        /// <summary>
        /// 一个Now始终为0的时钟实例
        /// </summary>
        public static IClock Zero { get; private set; } = new ZeroClock();
        /// <summary>
        /// 一个基于计时器的时钟实例
        /// </summary>
        public static IClock Stopwatch { get; private set; } = new StopwatchClock();
        /// <summary>
        /// 一个基于系统UTC时间的时钟实例，返回当前到Unix纪元的总秒数
        /// </summary>
        public static IClock DateTime { get; private set; } = new DateTimeClock();

        private static Clock _gameTime = new Clock();
        private static Clock _stopwatchCached = new Clock();
        private static Clock _dateTimeCached = new Clock();
        

        /// <summary>
        /// 一个基于游戏缩放时间的时钟实例
        /// </summary>
        public static IDeltaClock GameTime => _gameTime;
        /// <summary>
        /// 一个基于计时器的缓存时钟实例，每帧自动更新一次缓存
        /// </summary>
        public static IDeltaClock StopwatchCached => _stopwatchCached;
        /// <summary>
        /// 一个基于系统UTC时间的缓存时钟实例，每帧自动更新一次缓存
        /// </summary>
        public static IDeltaClock DateTimeCached => _dateTimeCached;

        internal static void Initialize(in FrameUpdateEvent ev)
        {
            Update(ev);
            InitializeOtherClocks(ev);
        }

        internal static void Update(in FrameUpdateEvent ev)
        {
            _gameTime.Update(ev.TotalTime);
            _stopwatchCached.Update(Stopwatch.Now);
            _dateTimeCached.Update(DateTime.Now);
            UpdateOtherClocks(ev);
        }

        static partial void InitializeOtherClocks(in FrameUpdateEvent ev);
        static partial void UpdateOtherClocks(in FrameUpdateEvent ev);

        /// <summary>
        /// 获取指定类型的时钟实例，可从GetClock方法获取对应的静态时钟实例
        /// </summary>
        public enum ClockType
        {
            /// <summary>
            /// 表示一个始终为零的时钟实例
            /// </summary>
            Zero = -1,
            /// <summary>
            /// 表示外部默认的时钟实例
            /// </summary>
            Default,
            GameTime,
            Stopwatch,
            StopwatchCached,
            DateTime,
            DateTimeCached,
#if UNITY_5_3_OR_NEWER
            GameUnscaleTime = 100,
            FixedTime = 101,
            FixedUnscaleTime = 102,
#endif
            Custom = 200
        }
        
        public static IClock GetClock(ClockType type, IClock defaultClock = null, IClock customClock = null)
        {
            return type switch
            {
                ClockType.Zero => Zero,
                ClockType.Default => defaultClock,
                ClockType.GameTime => GameTime,
                ClockType.Stopwatch => Stopwatch,
                ClockType.StopwatchCached => StopwatchCached,
                ClockType.DateTime => DateTime,
                ClockType.DateTimeCached => DateTimeCached,
#if UNITY_5_3_OR_NEWER
                ClockType.GameUnscaleTime => GameUnscaleTime,
                ClockType.FixedTime => FixedTime,
                ClockType.FixedUnscaleTime => FixedUnscaleTime,
#endif
                ClockType.Custom => customClock,
                _ => null,
            };
        }

    }
}