using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Jamiras.ViewModels;

namespace Jamiras.Controls
{
    /// <summary>
    /// Default view for <see cref="TaskDialogViewModel"/>.
    /// </summary>
    public partial class TaskDialogView : UserControl
    {
        // Fluent-style glyphs: info "i", warning "!", error "x"
        private const string InfoGlyph = "M11 10h2v7h-2zM11 6h2v2h-2z";
        private const string WarningGlyph = "M11 5h2v9h-2zM11 16h2v2h-2z";
        private const string ErrorGlyph = "M7.4 6 12 10.6 16.6 6 18 7.4 13.4 12 18 16.6 16.6 18 12 13.4 7.4 18 6 16.6 10.6 12 6 7.4z";

        /// <summary>
        /// Initializes a new instance of the <see cref="TaskDialogView"/> class.
        /// </summary>
        public TaskDialogView()
        {
            InitializeComponent();
        }

        /// <inheritdoc />
        protected override void OnDataContextChanged(System.EventArgs e)
        {
            base.OnDataContextChanged(e);

            var viewModel = DataContext as TaskDialogViewModel;
            var kind = (viewModel != null) ? viewModel.IconKind : TaskDialogViewModel.Icon.None;

            string glyph, brushKey;
            switch (kind)
            {
                case TaskDialogViewModel.Icon.Info: glyph = InfoGlyph; brushKey = "JamirasInfoBrush"; break;
                case TaskDialogViewModel.Icon.Warning: glyph = WarningGlyph; brushKey = "JamirasWarningBrush"; break;
                case TaskDialogViewModel.Icon.Error: glyph = ErrorGlyph; brushKey = "JamirasErrorBrush"; break;
                default: iconBadge.IsVisible = false; return;
            }

            iconBadge.IsVisible = true;
            icon.Data = Geometry.Parse(glyph);
            iconBadge[!Border.BackgroundProperty] = iconBadge.GetResourceObservable(brushKey).ToBinding();
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape && DataContext is TaskDialogViewModel viewModel)
            {
                viewModel.CancelCommand.Execute();
                e.Handled = true;
                return;
            }

            base.OnKeyDown(e);
        }
    }
}
