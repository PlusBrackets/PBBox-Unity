/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox
{
    public static partial class Log
    {
        public static string DecoException(string msg, string tag = null, string logger = null)
        {
            string temp = " " + msg;
            if (!string.IsNullOrEmpty(tag))
            {
#if UNITY_EDITOR
                temp = "<color=#008080>[" + tag + "]</color> " + temp;
#else
                    temp = "[" + tag + "]" + temp;
#endif
            }
            if (!string.IsNullOrEmpty(logger))
            {
#if UNITY_EDITOR
                temp = "<color=#808080>[" + logger + "]</color> " + temp;
#else
                    temp = "[" + logger + "]" + temp;
#endif
            }
#if UNITY_EDITOR
            temp = "<color=#FF00EA>[FetalError]</color> " + temp;
#else
                    temp = "[FetalError] " + temp;
#endif
            return temp;
        }

        /// <summary>
        /// PBBox格式的Exception
        /// </summary>
        public class FetalErrorException : Exception
        {
            public string Tag { get; private set; }
            public string Logger { get; private set; }
            public string MessageRaw { get; private set; }

            public FetalErrorException(string message, string tag = null, string loggerName = null)
            : base(DecoException(message, tag, loggerName))
            {
                MessageRaw = message;
                Tag = tag;
                Logger = loggerName;
            }

            public FetalErrorException(string message, Exception innerException, string tag = null, string loggerName = null)
            : base(DecoException(message, tag, loggerName), innerException)
            {
                MessageRaw = message;
                Tag = tag;
                Logger = loggerName;
            }


        }
    }
}