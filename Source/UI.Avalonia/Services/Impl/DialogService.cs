using Jamiras.Components;
using Jamiras.Controls;
using Jamiras.Services;
using Jamiras.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Jamiras.UI.Services.Impl
{
    [Export(typeof(IDialogService))]
    internal class DialogService : IDialogService
    {
        private readonly ILogger _logger = Logger.GetLogger("DialogService");

        public DialogService()
        {
            RegisterDialogHandler(typeof(MessageBoxViewModel), CreateMessageBoxView);
            RegisterDialogHandler(typeof(TaskDialogViewModel), vm => new TaskDialogView());
            RegisterDialogHandler(typeof(ColorPickerDialogViewModel), CreateColorPickerView);
        }

        private Control CreateMessageBoxView(DialogViewModelBase viewModel)
        {
            var textBlock = new SelectableTextBlock();
            textBlock.MaxWidth = 560;
            textBlock.TextWrapping = TextWrapping.Wrap;
            textBlock.Bind(SelectableTextBlock.TextProperty, new Binding("Message"));
            return new OkCancelView(textBlock);
        }

        private Control CreateColorPickerView(DialogViewModelBase viewModel)
        {
            var colorView = new ColorView();
            colorView.IsAlphaEnabled = false;
            colorView.IsAlphaVisible = false;
            colorView.Bind(ColorView.ColorProperty, new Binding("SelectedColor") { Mode = BindingMode.TwoWay });
            return new OkCancelView(colorView);
        }

        public Window MainWindow
        {
            get { return _mainWindow; }
            set
            {
                if (_mainWindow != value)
                {
                    _mainWindow = value;

                    _dialogStack = new Stack<Window>();
                    _dialogStack.Push(_mainWindow);
                }
            }
        }
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private Window _mainWindow;

        private Stack<Window> _dialogStack;

        private Dictionary<Type, Func<DialogViewModelBase, Control>> _createViewDelegates;

        public string DefaultWindowTitle
        {
            get
            {
                if (!string.IsNullOrEmpty(_defaultWindowTitle))
                    return _defaultWindowTitle;

                if (_mainWindow != null)
                    return _mainWindow.Title;

                return null;
            }
            set
            {
                _defaultWindowTitle = value;
            }
        }
        private string _defaultWindowTitle;

        public void RegisterDialogHandler(Type viewModelType, Func<DialogViewModelBase, Control> createViewDelegate)
        {
            if (!typeof(DialogViewModelBase).IsAssignableFrom(viewModelType))
                throw new ArgumentException(viewModelType.Name + " does not inherit from DialogViewModelBase", "viewModelType");

            if (_createViewDelegates == null)
                _createViewDelegates = new Dictionary<Type, Func<DialogViewModelBase, Control>>();

            _createViewDelegates[viewModelType] = createViewDelegate;
        }

        public DialogResult ShowDialog(DialogViewModelBase viewModel)
        {
            if (_mainWindow == null)
                throw new InvalidOperationException("Cannot show dialog without setting MainWindow");

            _logger.Write("Showing {0} dialog: {1}", viewModel.GetType().Name, viewModel.DialogTitle);

            var createViewDelegate = GetHandler(viewModel.GetType());
            if (createViewDelegate == null)
                throw new ArgumentException("No view registered for " + viewModel.GetType().Name, "viewModel");
            var view = createViewDelegate(viewModel);
            if (view == null)
                throw new InvalidOperationException("Handler for " + viewModel.GetType().Name + " did not generate a view");

            Window window = new Window();
            window.Content = view;
            window.DataContext = viewModel;

            if (string.IsNullOrEmpty(viewModel.DialogTitle))
                viewModel.DialogTitle = DefaultWindowTitle;

            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            if (!viewModel.CanResize)
            {
                window.CanResize = false;
                window.CanMinimize = false;
                window.CanMaximize = false;
                window.SizeToContent = SizeToContent.WidthAndHeight;
            }
            else if ((bool)viewModel.GetValue(DialogViewModelBase.IsLocationRememberedProperty))
            {
                var windowSettingsRepository = ServiceRepository.Instance.FindService<IWindowSettingsRepository>();
                windowSettingsRepository.RestoreSettings(window);

                window.Closed += (o, e) => windowSettingsRepository.RememberSettings((Window)o);
            }

            window.ShowInTaskbar = false;
            window.Bind(Window.TitleProperty, new Binding("DialogTitle"));

            EventHandler closeHandler = null;
            EventHandler<WindowClosingEventArgs> preventCloseHandler = (o, e) =>
            {
                e.Cancel = true;
            };

            PropertyChangedEventHandler propertyChangedHandler = (o, e) =>
            {
                if (e.PropertyName == "DialogResult" && viewModel.DialogResult != DialogResult.None)
                {
                    _logger.Write("Closing dialog ({0}): {1}", viewModel.DialogResult, viewModel.DialogTitle);

                    window.Closing -= preventCloseHandler;
                    window.Closed -= closeHandler;
                    Dispatcher.UIThread.Post(window.Close);
                }
            };

            closeHandler = (o, e) =>
            {
                if (viewModel.DialogResult == DialogResult.None)
                {
                    viewModel.PropertyChanged -= propertyChangedHandler;
                    viewModel.SetValue(DialogViewModelBase.DialogResultProperty, DialogResult.Cancel);
                }

                _logger.Write("Dialog closed ({0}): {1}", viewModel.DialogResult, viewModel.DialogTitle);
            };

            window.Opened += (o, e) =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    EnsureVisible(window);

                    _logger.WriteVerbose("Focusing first field");
                    var first = window.FocusManager?.FindFirstFocusableElement();
                    if (first != null)
                        first.Focus(NavigationMethod.Tab);
                });
            };

            viewModel.PropertyChanged += propertyChangedHandler;

            if (!viewModel.CanClose)
                window.Closing += preventCloseHandler;
            else
                window.Closed += closeHandler;

            var owner = _dialogStack.Peek();
            _dialogStack.Push(window);

            try
            {
                DispatcherWait.WaitFor(window.ShowDialog(owner));
            }
            finally
            {
                _dialogStack.Pop();
                viewModel.PropertyChanged -= propertyChangedHandler;
            }

            return viewModel.DialogResult;
        }

        public Window GetTopMostDialog()
        {
            if (_dialogStack == null || _dialogStack.Count == 0)
                return null;

            return _dialogStack.Peek();
        }

        // keeps a restored or centered window entirely within the working area of the screen it's on
        private static void EnsureVisible(Window window)
        {
            var screen = window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary;
            if (screen == null)
                return;

            var workArea = screen.WorkingArea;
            var size = PixelSize.FromSize(window.Bounds.Size, screen.Scaling);
            var x = window.Position.X;
            var y = window.Position.Y;

            if (x + size.Width > workArea.Right)
                x = workArea.Right - size.Width;
            if (y + size.Height > workArea.Bottom)
                y = workArea.Bottom - size.Height;
            if (x < workArea.X)
                x = workArea.X;
            if (y < workArea.Y)
                y = workArea.Y;

            if (x != window.Position.X || y != window.Position.Y)
                window.Position = new PixelPoint(x, y);
        }

        private Func<DialogViewModelBase, Control> GetHandler(Type type)
        {
            Func<DialogViewModelBase, Control> createViewDelegate;
            if (_createViewDelegates.TryGetValue(type, out createViewDelegate))
                return createViewDelegate;

            type = type.BaseType;
            if (type != typeof(DialogViewModelBase))
                return GetHandler(type);

            return null;
        }

        public bool HasDialogHandler(Type type)
        {
            return GetHandler(type) != null;
        }
    }
}
