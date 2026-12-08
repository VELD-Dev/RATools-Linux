using Jamiras.Components;
using Jamiras.Services;
using Avalonia.Input.Platform;

namespace Jamiras.UI.Services.Impl
{
    [Export(typeof(IClipboardService))]
    internal class ClipboardService : IClipboardService
    {
        private static IClipboard GetClipboard()
        {
            var dialogService = ServiceRepository.Instance.FindService<IDialogService>();
            var window = dialogService.GetTopMostDialog() ?? dialogService.MainWindow;
            return window?.Clipboard;
        }

        public void SetData(string text)
        {
            var clipboard = GetClipboard();
            if (clipboard != null)
                DispatcherWait.WaitFor(clipboard.SetTextAsync(text));
        }

        public string GetText()
        {
            var clipboard = GetClipboard();
            if (clipboard == null)
                return null;

            return DispatcherWait.WaitFor(clipboard.TryGetTextAsync());
        }
    }
}
