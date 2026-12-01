/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

namespace PBBox.Core.Events
{
    /// <summary>
    /// 帧更新事件数据
    /// </summary>
    public readonly struct FrameUpdateEvent
    {
        public readonly float DeltaTime;
        public readonly float UnscaledDeltaTime;
        public readonly double TotalTime;
        public readonly double UnscaledTotalTime;

        public FrameUpdateEvent(float deltaTime, float unscaledDeltaTime, double totalTime, double unscaledTotalTime)
        {
            DeltaTime = deltaTime;
            UnscaledDeltaTime = unscaledDeltaTime;
            TotalTime = totalTime;
            UnscaledTotalTime = unscaledTotalTime;
        }
    }
}