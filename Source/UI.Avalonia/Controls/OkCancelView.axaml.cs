using Avalonia.Controls;

namespace Jamiras.Controls
{
    /// <summary>
    /// Wraps content in a dialog layout with OK/Cancel (and optional No and extra) buttons bound to a <see cref="ViewModels.DialogViewModelBase"/>.
    /// </summary>
    public partial class OkCancelView : ContentControl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="OkCancelView"/> class.
        /// </summary>
        public OkCancelView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="OkCancelView"/> class.
        /// </summary>
        /// <param name="content">The content to display above the buttons.</param>
        public OkCancelView(Control content)
            : this()
        {
            Content = content;
        }
    }
}
