using Avalonia.Media;

namespace Jamiras.ViewModels
{
    /// <summary>
    /// ViewModel for displaying a color picker dialog.
    /// </summary>
    public sealed class ColorPickerDialogViewModel : DialogViewModelBase
    {
        /// <summary>
        /// Gets or sets the selected color.
        /// </summary>
        public Color SelectedColor { get; set; }

        /// <summary>
        /// Shows the dialog for the view model.
        /// </summary>
        /// <returns>How the dialog was closed.</returns>
        public new DialogResult ShowDialog()
        {
            return _dialogService.ShowDialog(this);
        }
    }
}
