using Avalonia;
using Avalonia.Controls;

namespace Jamiras.Controls
{
    /// <summary>
    /// Attached properties for <see cref="Grid"/> layouts.
    /// </summary>
    public class GridUtils
    {
        static GridUtils()
        {
            HidesRowProperty.Changed.AddClassHandler<GridSplitter>(OnHidesRowChanged);
        }

        /// <summary>
        /// Property for collapsing a row of the parent <see cref="Grid"/> while a <see cref="GridSplitter"/> is hidden.
        /// </summary>
        public static readonly AttachedProperty<int> HidesRowProperty =
            AvaloniaProperty.RegisterAttached<GridUtils, GridSplitter, int>("HidesRow", -1);

        /// <summary>
        /// Gets the index of the row to hide when the splitter is hidden.
        /// </summary>
        public static int GetHidesRow(GridSplitter target)
        {
            return target.GetValue(HidesRowProperty);
        }

        /// <summary>
        /// Sets the index of the row to hide when the splitter is hidden.
        /// </summary>
        public static void SetHidesRow(GridSplitter target, int value)
        {
            target.SetValue(HidesRowProperty, value);
        }

        private static readonly AttachedProperty<GridLength> HiddenSizeProperty =
            AvaloniaProperty.RegisterAttached<GridUtils, RowDefinition, GridLength>("HiddenSize");

        private static void OnHidesRowChanged(GridSplitter splitter, AvaloniaPropertyChangedEventArgs e)
        {
            if ((int)e.NewValue == -1)
            {
                splitter.PropertyChanged -= SplitterPropertyChanged;
            }
            else if ((int)e.OldValue == -1)
            {
                splitter.PropertyChanged += SplitterPropertyChanged;
                if (!splitter.IsVisible)
                    UpdateRow(splitter);
            }
        }

        private static void SplitterPropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.IsVisibleProperty)
                UpdateRow((GridSplitter)sender);
        }

        private static void UpdateRow(GridSplitter splitter)
        {
            var grid = splitter.Parent as Grid;
            if (grid == null)
                return;

            var rowIndex = GetHidesRow(splitter);
            if (rowIndex < 0 || rowIndex >= grid.RowDefinitions.Count)
                return;

            var row = grid.RowDefinitions[rowIndex];
            if (splitter.IsVisible)
            {
                row.Height = row.GetValue(HiddenSizeProperty);
            }
            else
            {
                row.SetValue(HiddenSizeProperty, row.Height);
                row.Height = new GridLength(0);
            }
        }
    }
}
