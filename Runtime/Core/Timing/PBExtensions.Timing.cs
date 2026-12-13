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
        /// 可忽略异步方法的警告，不处理异常
        /// </summary>
        public static void FireAndForget(this Task task) { }

        /// <summary>
        /// 可忽略异步方法的警告，并在发生异常时通过onError回调处理异常
        /// </summary>
        /// <param name="task"></param>
        /// <param name="onError"></param>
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

        public static void FireAndForget(this ValueTask task)
        {
        }

        public static void FireAndForget(this ValueTask task, Action<Exception> onError)
        {
            if(task == null)
            {
                return;
            }
            var _ = ProcessValueTask(task, onError);
        }

        public static void FireAndForget<T>(this ValueTask<T> task)
        {
        }

        public static void FireAndForget<T>(this ValueTask<T> task, Action<Exception> onError)
        {
            if(task == null)
            {
                return;
            }
            var _ = ProcessValueTask(task, onError);
        }

        private static async ValueTask ProcessValueTask(ValueTask task, Action<Exception> onError)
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

        private static async ValueTask ProcessValueTask<T>(ValueTask<T> task, Action<Exception> onError)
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