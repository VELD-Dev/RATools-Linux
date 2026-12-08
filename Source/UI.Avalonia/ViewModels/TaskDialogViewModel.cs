using System;
using System.Collections.Generic;
using Jamiras.Commands;

namespace Jamiras.ViewModels
{
    /// <summary>
    /// ViewModel for displaying a message with an optional icon and a standard set of buttons.
    /// </summary>
    public sealed class TaskDialogViewModel : DialogViewModelBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TaskDialogViewModel"/> class.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="detail">Additional information to display.</param>
        public TaskDialogViewModel(string message, string detail)
        {
            Message = message;
            Detail = detail;
        }

        /// <summary>
        /// Gets or sets the message to display.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the additional detail message to display.
        /// </summary>
        public string Detail { get; set; }

        /// <summary>
        /// The icon to show on the Task Dialog
        /// </summary>
        public enum Icon
        {
            /// <summary>
            /// No icon
            /// </summary>
            None = 0,

            /// <summary>
            /// The information icon (blue circle)
            /// </summary>
            Info = -3,

            /// <summary>
            /// The warning icon (yellow triangle)
            /// </summary>
            Warning = -1,

            /// <summary>
            /// The error icon (red octagon)
            /// </summary>
            Error = -2,
        }

        /// <summary>
        /// Specifies the icon to show in the dialog
        /// </summary>
        public void SetIcon(Icon icon)
        {
            _icon = icon;
        }
        private Icon _icon = Icon.None;

        /// <summary>
        /// The buttons to show on the Task Dialog
        /// </summary>
        public enum Buttons
        {
            /// <summary>
            /// Just the OK button
            /// </summary>
            OK = 1,

            /// <summary>
            /// The OK and Cancel buttons
            /// </summary>
            OKCancel = 9,

            /// <summary>
            /// The Yes and No buttons
            /// </summary>
            YesNo = 6,

            /// <summary>
            /// The Yes, No, and Cancel buttons
            /// </summary>
            YesNoCancel = 14,

            /// <summary>
            /// The Retry and Cancel buttons.
            /// </summary>
            RetryCancel = 24,
        }

        /// <summary>
        /// Specifies the icon to show in the dialog
        /// </summary>
        public void SetButtons(Buttons buttons)
        {
            _buttons = buttons;
        }
        private Buttons _buttons = Buttons.OK;

        /// <summary>
        /// Gets the icon to show in the dialog.
        /// </summary>
        public Icon IconKind
        {
            get { return _icon; }
        }

        /// <summary>
        /// Gets the buttons to show in the dialog, in display order.
        /// </summary>
        public IEnumerable<CommandViewModel> ButtonCommands
        {
            get
            {
                switch (_buttons)
                {
                    case Buttons.OKCancel:
                        return new[] { CreateButton("OK", DialogResult.Ok, true), CreateButton("Cancel", DialogResult.Cancel) };
                    case Buttons.YesNo:
                        return new[] { CreateButton("Yes", DialogResult.Yes, true), CreateButton("No", DialogResult.No) };
                    case Buttons.YesNoCancel:
                        return new[] { CreateButton("Yes", DialogResult.Yes, true), CreateButton("No", DialogResult.No), CreateButton("Cancel", DialogResult.Cancel) };
                    case Buttons.RetryCancel:
                        return new[] { CreateButton("Retry", DialogResult.Retry, true), CreateButton("Cancel", DialogResult.Cancel) };
                    default:
                        return new[] { CreateButton("OK", DialogResult.Ok, true) };
                }
            }
        }

        private CommandViewModel CreateButton(string label, DialogResult result, bool isDefault = false)
        {
            return new CommandViewModel(label, new DelegateCommand(() => DialogResult = result)) { IsSelected = isDefault };
        }

        /// <summary>
        /// Closes the dialog with the result of the button that best matches "cancel".
        /// </summary>
        protected override void ExecuteCancelCommand()
        {
            switch (_buttons)
            {
                case Buttons.OK:
                    DialogResult = DialogResult.Ok;
                    break;
                case Buttons.YesNo:
                    DialogResult = DialogResult.No;
                    break;
                default:
                    DialogResult = DialogResult.Cancel;
                    break;
            }
        }

        private bool ShowTaskDialog()
        {
            if (!_dialogService.HasDialogHandler(typeof(TaskDialogViewModel)))
                return false;

            _dialogService.ShowDialog(this);
            return true;
        }

        /// <summary>
        /// Shows the provided message in a simple dialog.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="detail">Additional information to display.</param>
        public static void ShowMessage(string message, string detail)
        {
            var vm = new TaskDialogViewModel(message, detail);

            if (!vm.ShowTaskDialog())
                MessageBoxViewModel.ShowMessage(message + "\n\n" + detail);
        }

        /// <summary>
        /// Shows the provided message in a simple dialog with the specified buttons.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="detail">Additional information to display.</param>
        /// <param name="buttons">The buttons to display.</param>
        public static DialogResult ShowPrompt(string message, string detail, Buttons buttons = Buttons.YesNo)
        {
            var vm = new TaskDialogViewModel(message, detail);
            vm.SetButtons(buttons);

            if (!vm.ShowTaskDialog())
            {
                var messageBoxViewModel = new MessageBoxViewModel(message + "\n\n" + detail);
                switch (buttons)
                {
                    case Buttons.YesNo: return messageBoxViewModel.ShowYesNoDialog();
                    case Buttons.YesNoCancel: return messageBoxViewModel.ShowYesNoCancelDialog();
                    case Buttons.RetryCancel: return messageBoxViewModel.ShowRetryCancelDialog();
                    default: throw new NotImplementedException(buttons.ToString());
                }
            }

            return vm.DialogResult;
        }

        /// <summary>
        /// Shows the provided message in a simple dialog with a warning icon.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="detail">Additional information to display.</param>
        public static void ShowWarningMessage(string message, string detail)
        {
            var vm = new TaskDialogViewModel(message, detail);
            vm.SetIcon(Icon.Warning);

            if (!vm.ShowTaskDialog())
            {
                var messageBoxViewModel = new MessageBoxViewModel(message + "\n\n" + detail);
                messageBoxViewModel.DialogTitle = "Warning";
                messageBoxViewModel.ShowDialog();
            }
        }

        /// <summary>
        /// Shows the provided message in a simple dialog with a warning icon and the specified buttons.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="detail">Additional information to display.</param>
        /// <param name="buttons">The buttons to display.</param>
        public static DialogResult ShowWarningPrompt(string message, string detail, Buttons buttons = Buttons.YesNo)
        {
            var vm = new TaskDialogViewModel(message, detail);
            vm.SetIcon(Icon.Warning);
            vm.SetButtons(buttons);

            if (!vm.ShowTaskDialog())
            {
                var messageBoxViewModel = new MessageBoxViewModel(message + "\n\n" + detail);
                messageBoxViewModel.DialogTitle = "Warning";
                switch (buttons)
                {
                    case Buttons.YesNo: return messageBoxViewModel.ShowYesNoDialog();
                    case Buttons.YesNoCancel: return messageBoxViewModel.ShowYesNoCancelDialog();
                    case Buttons.RetryCancel: return messageBoxViewModel.ShowRetryCancelDialog();
                    default: throw new NotImplementedException(buttons.ToString());
                }
            }

            return vm.DialogResult;
        }

        /// <summary>
        /// Shows the provided message in a simple dialog with an error icon.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="detail">Additional information to display.</param>
        public static void ShowErrorMessage(string message, string detail)
        {
            var vm = new TaskDialogViewModel(message, detail);
            vm.SetIcon(Icon.Error);

            if (!vm.ShowTaskDialog())
            {
                var messageBoxViewModel = new MessageBoxViewModel(message + "\n\n" + detail);
                messageBoxViewModel.DialogTitle = "Error";
                messageBoxViewModel.ShowDialog();
            }
        }

        /// <summary>
        /// Shows the provided message in a simple dialog with an error icon.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="detail">Additional information to display.</param>
        /// <param name="title">The title to use for the dialog.</param>
        public static void ShowErrorMessage(string message, string detail, string title)
        {
            var vm = new TaskDialogViewModel(message, detail);
            vm.DialogTitle = title;
            vm.SetIcon(Icon.Error);

            if (!vm.ShowTaskDialog())
            {
                var messageBoxViewModel = new MessageBoxViewModel(message + "\n\n" + detail);
                messageBoxViewModel.DialogTitle = title;
                messageBoxViewModel.ShowDialog();
            }
        }
    }
}
