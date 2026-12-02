/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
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

        /// <summary>
        /// 主动更新缓存时钟的时间
        /// </summary>
        public static void UpdateCachedClocks()
        {
            _stopwatchCached.Update(Stopwatch.Now);
            _dateTimeCached.Update(DateTime.Now);
        }

    }
}