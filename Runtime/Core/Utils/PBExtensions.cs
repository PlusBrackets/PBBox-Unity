/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;
using System.Threading.Tasks;

namespace PBBox
{
    public static partial class PBExtensions
    {

        /// <summary>
        /// 从字符串中获取稳定HashCode
        /// </summary>
        /// <param name="eventName"></param>
        /// <returns></returns>
        public static int GetStableHashCode(this string str)
        {
            if (string.IsNullOrEmpty(str))
                return 0;

            unchecked
            {
                int hash = 23;
                foreach (char c in str)
                {
                    hash = hash * 31 + c;
                }
                return hash;
            }
        }

        public static void FireAndForget(this Task task) { }

        public static void FireAndForget(this Task task, Action<Exception> onError)
        {
            if(task == null)
            {
                return;
            }
            var _ = ProcessTask(task, onError);
        }

        private static async Task ProcessTask(Task task, Action<Exception> onError)
        {
            try
            {
                await task.ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                // Task was canceled, do nothing
            }
            catch (Exception ex)
            {
                if (onError != null)
                {
                    onError.Invoke(ex);
                }
                else
                {
                    Log.Error(ex);
                }
            }
        }
    }
}