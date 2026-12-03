/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

namespace PBBox.Core.Events
{
    /// <summary>
    /// PBBox内置的一些事件
    /// </summary>
    public static partial class PBEvents
    {
        internal static EventSubject<FrameUpdateEvent> FrameUpdateSubject { get; private set; } = null;
        internal static EventSubject<FrameUpdateEvent> FrameLateUpdateSubject { get; private set; } = null;
        internal static EventSubject ApplicationQuitSubject { get; private set; } = null;

        /// <summary>
        /// 帧更新事件
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnFrameUpdate
        {
            get
            {
                if (FrameUpdateSubject == null)
                {
                    FrameUpdateSubject = new EventSubject<FrameUpdateEvent>();
                }
                return FrameUpdateSubject;
            }
        }

        /// <summary>
        /// LateUpdate事件，在帧更新事件之后触发
        /// </summary>
        public static IEventSubjectIn<FrameUpdateEvent> OnFrameLateUpdate
        {
            get
            {
                if (FrameLateUpdateSubject == null)
                {
                    FrameLateUpdateSubject = new EventSubject<FrameUpdateEvent>();
                }
                return FrameLateUpdateSubject;
            }
        }

        /// <summary>
        /// 应用程序退出事件
        /// </summary>
        public static IEventSubjectNoParam OnApplicationQuit
        {
            get
            {
                if (ApplicationQuitSubject == null)
                {
                    ApplicationQuitSubject = new EventSubject();
                }
                return ApplicationQuitSubject;
            }
        }
    }
}