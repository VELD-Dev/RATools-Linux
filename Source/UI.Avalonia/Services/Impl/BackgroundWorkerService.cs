using System;
using System.ComponentModel;
using Avalonia.Threading;
using Jamiras.Components;
using Jamiras.Services;

namespace Jamiras.UI.Services.Impl
{
    [Export(typeof(IBackgroundWorkerService))]
    internal class BackgroundWorkerService : IBackgroundWorkerService
    {
        [ImportingConstructor]
        public BackgroundWorkerService(IExceptionDispatcher exceptionDispatcher)
        {
            _exceptionDispatcher = exceptionDispatcher;
        }

        private readonly IExceptionDispatcher _exceptionDispatcher;
        public void RunAsync(Action action)
        {
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += new DoWorkEventHandler((o, e) => action());
            worker.RunWorkerCompleted += new RunWorkerCompletedEventHandler((o, e) =>
            {
                if (e.Error != null)
                    _exceptionDispatcher.TryHandleException(e.Error);
            });
            worker.RunWorkerAsync();
        }

        public void InvokeOnUiThread(Action action)
        {
            if (Dispatcher.UIThread.CheckAccess())
                action();
            else
                Dispatcher.UIThread.Invoke(action);
        }
    }
}
