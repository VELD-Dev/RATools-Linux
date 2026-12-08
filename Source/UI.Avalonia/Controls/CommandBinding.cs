using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace Jamiras.Controls
{
    /// <summary>
    /// Attached properties for binding commands to input events.
    /// </summary>
    /// <remarks>
    /// For keyboard shortcuts on menu items, use Avalonia's <see cref="MenuItem.InputGesture"/> and <see cref="MenuItem.HotKey"/>.
    /// </remarks>
    public class CommandBinding
    {
        static CommandBinding()
        {
            DoubleClickCommandProperty.Changed.AddClassHandler<InputElement>(OnDoubleClickCommandChanged);
            FileDropCommandProperty.Changed.AddClassHandler<InputElement>(OnFileDropCommandChanged);
        }

        /// <summary>
        /// Property for binding a command to a double-click event.
        /// </summary>
        public static readonly AttachedProperty<ICommand> DoubleClickCommandProperty =
            AvaloniaProperty.RegisterAttached<CommandBinding, InputElement, ICommand>("DoubleClickCommand");

        /// <summary>
        /// Gets the double click command for the provided element.
        /// </summary>
        public static ICommand GetDoubleClickCommand(InputElement target)
        {
            return target.GetValue(DoubleClickCommandProperty);
        }

        /// <summary>
        /// Sets the double click command for the provided element.
        /// </summary>
        public static void SetDoubleClickCommand(InputElement target, ICommand value)
        {
            target.SetValue(DoubleClickCommandProperty, value);
        }

        private static void OnDoubleClickCommandChanged(InputElement element, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.NewValue != null && e.OldValue == null)
                element.DoubleTapped += OnDoubleTapped;
            else if (e.NewValue == null && e.OldValue != null)
                element.DoubleTapped -= OnDoubleTapped;
        }

        private static void OnDoubleTapped(object sender, TappedEventArgs e)
        {
            var element = (InputElement)sender;
            var command = GetDoubleClickCommand(element);
            var parameter = GetDoubleClickCommandParameter(element);
            if (command != null && command.CanExecute(parameter))
            {
                command.Execute(parameter);
                e.Handled = true;
            }
        }

        /// <summary>
        /// Property for providing a parameter to the <see cref="DoubleClickCommandProperty"/>.
        /// </summary>
        public static readonly AttachedProperty<object> DoubleClickCommandParameterProperty =
            AvaloniaProperty.RegisterAttached<CommandBinding, InputElement, object>("DoubleClickCommandParameter");

        /// <summary>
        /// Gets the double click command parameter for the provided element.
        /// </summary>
        public static object GetDoubleClickCommandParameter(InputElement target)
        {
            return target.GetValue(DoubleClickCommandParameterProperty);
        }

        /// <summary>
        /// Sets the double click command parameter for the provided element.
        /// </summary>
        public static void SetDoubleClickCommandParameter(InputElement target, object value)
        {
            target.SetValue(DoubleClickCommandParameterProperty, value);
        }

        /// <summary>
        /// Property for binding a command to files being dropped on an element. The command parameter is a string[] of file paths.
        /// </summary>
        public static readonly AttachedProperty<ICommand> FileDropCommandProperty =
            AvaloniaProperty.RegisterAttached<CommandBinding, InputElement, ICommand>("FileDropCommand");

        /// <summary>
        /// Gets the file drop command for the provided element.
        /// </summary>
        public static ICommand GetFileDropCommand(InputElement target)
        {
            return target.GetValue(FileDropCommandProperty);
        }

        /// <summary>
        /// Sets the file drop command for the provided element.
        /// </summary>
        public static void SetFileDropCommand(InputElement target, ICommand value)
        {
            target.SetValue(FileDropCommandProperty, value);
        }

        private static void OnFileDropCommandChanged(InputElement element, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.NewValue != null && e.OldValue == null)
            {
                DragDrop.SetAllowDrop(element, true);
                element.AddHandler(DragDrop.DragOverEvent, OnFileDragOver);
                element.AddHandler(DragDrop.DropEvent, OnFileDrop);
            }
            else if (e.NewValue == null && e.OldValue != null)
            {
                DragDrop.SetAllowDrop(element, false);
                element.RemoveHandler(DragDrop.DragOverEvent, OnFileDragOver);
                element.RemoveHandler(DragDrop.DropEvent, OnFileDrop);
            }
        }

        private static string[] GetDroppedFiles(DragEventArgs e)
        {
            var files = e.DataTransfer.TryGetFiles();
            if (files == null)
                return null;

            return files.Select(f => f.TryGetLocalPath()).Where(p => p != null).ToArray();
        }

        private static void OnFileDragOver(object sender, DragEventArgs e)
        {
            e.DragEffects = DragDropEffects.None;

            if (e.DataTransfer.Contains(DataFormat.File))
            {
                var command = GetFileDropCommand((InputElement)sender);
                var files = GetDroppedFiles(e);
                if (command != null && files != null && command.CanExecute(files))
                    e.DragEffects = DragDropEffects.Copy;
            }

            e.Handled = true;
        }

        private static void OnFileDrop(object sender, DragEventArgs e)
        {
            var command = GetFileDropCommand((InputElement)sender);
            var files = GetDroppedFiles(e);
            if (command != null && files != null && files.Length > 0)
            {
                command.Execute(files);
                e.Handled = true;
            }
        }
    }
}
