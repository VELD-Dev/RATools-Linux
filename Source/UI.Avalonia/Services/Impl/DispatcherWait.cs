using System.Threading.Tasks;
using Avalonia.Threading;

namespace Jamiras.Services
{
    /// <summary>
    /// Allows synchronous callers to wait on asynchronous Avalonia APIs (dialogs, pickers, clipboard)
    /// without blocking the UI thread, the same way WPF's modal ShowDialog pumps messages.
    /// </summary>
    internal static class DispatcherWait
    {
        /// <summary>
        /// Processes UI messages until <paramref name="task"/> completes, then returns its result.
        /// </summary>
        public static T WaitFor<T>(Task<T> task)
        {
            WaitFor((Task)task);
            return task.GetAwaiter().GetResult();
        }

        /// <summary>
        /// Processes UI messages until <paramref name="task"/> completes.
        /// </summary>
        public static void WaitFor(Task task)
        {
            if (!task.IsCompleted)
            {
                if (Dispatcher.UIThread.CheckAccess())
                {
                    var frame = new DispatcherFrame();
                    task.ContinueWith(_ => Dispatcher.UIThread.Post(() => frame.Continue = false));
                    Dispatcher.UIThread.PushFrame(frame);
                }
                else
                {
                    task.Wait();
                }
            }

            task.GetAwaiter().GetResult();
        }
    }
}
