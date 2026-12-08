using Jamiras.DataModels;
using Jamiras.ViewModels;
using Jamiras.ViewModels.Grid;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Jamiras.Controls
{
    /// <summary>
    /// Displays a <see cref="GridViewModel"/>: a list of rows with one editable or read-only cell per <see cref="GridColumnDefinition"/>.
    /// </summary>
    public partial class GridView : UserControl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GridView"/> class.
        /// </summary>
        public GridView()
        {
            InitializeComponent();

            addRowButton.Click += AddRowButtonClick;
            AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        }

        private bool _hasFooter;

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="Rows"/>
        /// </summary>
        public static readonly StyledProperty<IEnumerable> RowsProperty =
            AvaloniaProperty.Register<GridView, IEnumerable>(nameof(Rows));

        /// <summary>
        /// Gets or sets the models to display, one per row.
        /// </summary>
        public IEnumerable Rows
        {
            get { return GetValue(RowsProperty); }
            set { SetValue(RowsProperty, value); }
        }

        private void RegenerateRowViewModels()
        {
            var rows = Rows;
            var columns = Columns;
            if (rows != null && columns != null)
            {
                var rowViewModels = new ObservableCollection<GridRowViewModel>();
                foreach (ModelBase model in rows)
                    rowViewModels.Add(new GridRowViewModel(model, columns, ModelBindingMode.Committed));

                RowViewModels = rowViewModels;
            }
        }

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="RowViewModels"/>
        /// </summary>
        public static readonly StyledProperty<ObservableCollection<GridRowViewModel>> RowViewModelsProperty =
            AvaloniaProperty.Register<GridView, ObservableCollection<GridRowViewModel>>(nameof(RowViewModels));

        /// <summary>
        /// Gets or sets the view models for each row.
        /// </summary>
        public ObservableCollection<GridRowViewModel> RowViewModels
        {
            get { return GetValue(RowViewModelsProperty); }
            set { SetValue(RowViewModelsProperty, value); }
        }

        private void BindRows()
        {
            var rowViewModels = RowViewModels;
            if (rowViewModels == null)
                return;

            if (_hasFooter && Columns != null)
            {
                foreach (var row in rowViewModels)
                    BindRow(row);

                UpdateSummaries();
            }

            if (_hasFooter || CanReorder)
                rowViewModels.CollectionChanged += OnRowsCollectionChanged;
        }

        private void OnRowsCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (_hasFooter)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        foreach (GridRowViewModel row in e.NewItems)
                            BindRow(row);
                        break;

                    case NotifyCollectionChangedAction.Remove:
                        foreach (GridRowViewModel row in e.OldItems)
                            UnbindRow(row);
                        break;
                }

                UpdateSummaries();
            }

            if (CanReorder)
            {
                foreach (var row in RowViewModels)
                {
                    if (row.Commands != null)
                        row.Commands.UpdateMoveCommands();
                }
            }
        }

        private void BindRow(GridRowViewModel row)
        {
            foreach (var column in Columns)
            {
                if (column.HasSummarizeFunction)
                    row.AddPropertyChangedHandler(column.SourceProperty, OnSummaryPropertyChanged);
            }
        }

        private void UnbindRow(GridRowViewModel row)
        {
            foreach (var column in Columns)
            {
                if (column.HasSummarizeFunction)
                    row.RemovePropertyChangedHandler(column.SourceProperty, OnSummaryPropertyChanged);
            }
        }

        private void OnSummaryPropertyChanged(object sender, ModelPropertyChangedEventArgs e)
        {
            Dispatcher.UIThread.Post(() =>
            {
                var rowViewModels = RowViewModels;
                foreach (var column in Columns)
                {
                    if (column.SourceProperty == e.Property)
                        column.Summarize(rowViewModels);
                }
            });
        }

        private void UpdateSummaries()
        {
            var rowViewModels = RowViewModels;
            foreach (var column in Columns)
                column.Summarize(rowViewModels);
        }

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="Columns"/>
        /// </summary>
        public static readonly StyledProperty<IEnumerable<GridColumnDefinition>> ColumnsProperty =
            AvaloniaProperty.Register<GridView, IEnumerable<GridColumnDefinition>>(nameof(Columns));

        /// <summary>
        /// Gets or sets the definitions of the columns to display.
        /// </summary>
        public IEnumerable<GridColumnDefinition> Columns
        {
            get { return GetValue(ColumnsProperty); }
            set { SetValue(ColumnsProperty, value); }
        }

        private void UpdateHeaders()
        {
            var columns = Columns == null ? new GridColumnDefinition[0] : Columns.ToArray();

            headerGrid.ColumnDefinitions.Clear();
            headerGrid.Children.Clear();
            foreach (var column in columns)
                headerGrid.ColumnDefinitions.Add(GenerateColumnDefinition(column));

            _hasFooter = false;
            for (int i = 0; i < columns.Length; i++)
            {
                var column = columns[i];

                var text = new TextBlock();
                text.Text = column.Header;
                if (IsRightAligned(column))
                    text.TextAlignment = TextAlignment.Right;
                Grid.SetColumn(text, i);
                headerGrid.Children.Add(text);

                if (column.FooterText != null || column.GetValue(GridColumnDefinition.SummarizeFunctionProperty) != null)
                    _hasFooter = true;
            }

            if (HasCommands)
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { SharedSizeGroup = "commands" });

            footerGrid.ColumnDefinitions.Clear();
            footerGrid.Children.Clear();
            footerBorder.IsVisible = _hasFooter;

            if (_hasFooter)
            {
                foreach (var column in columns)
                    footerGrid.ColumnDefinitions.Add(GenerateColumnDefinition(column));

                for (int i = 0; i < columns.Length; i++)
                {
                    var text = new TextBlock();
                    text.DataContext = columns[i];
                    text.Bind(TextBlock.TextProperty, new Binding("FooterText"));
                    if (IsRightAligned(columns[i]))
                        text.TextAlignment = TextAlignment.Right;

                    Grid.SetColumn(text, i);
                    footerGrid.Children.Add(text);
                }

                if (HasCommands)
                    footerGrid.ColumnDefinitions.Add(new ColumnDefinition { SharedSizeGroup = "commands" });
            }

            if (Rows != null)
                RegenerateRowViewModels();
            else if (RowViewModels != null)
                BindRows();
        }

        private static bool IsRightAligned(GridColumnDefinition column)
        {
            var displayTextColumn = column as DisplayTextColumnDefinition;
            if (displayTextColumn != null)
                return displayTextColumn.IsRightAligned;

            if (column is IntegerColumnDefinition || column is CurrencyColumnDefinition)
                return true;

            return false;
        }

        private static readonly Regex InvalidGroupNameCharacters = new Regex("[^A-Za-z0-9_]");

        internal static ColumnDefinition GenerateColumnDefinition(GridColumnDefinition column)
        {
            var definition = new ColumnDefinition();
            switch (column.WidthType)
            {
                case GridColumnWidthType.Fill:
                    definition.Width = new GridLength(1, GridUnitType.Star);
                    break;

                case GridColumnWidthType.Auto:
                    definition.Width = GridLength.Auto;
                    definition.SharedSizeGroup = "c_" + InvalidGroupNameCharacters.Replace(column.Header, "");
                    break;

                case GridColumnWidthType.Fixed:
                    // fixed widths were sized for WPF's smaller font and compact cells; scale them up and allow for the cell padding
                    definition.Width = new GridLength(Math.Ceiling(column.Width * 1.2) + 16);
                    break;
            }

            return definition;
        }

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="DoubleClickCommand"/>
        /// </summary>
        public static readonly StyledProperty<ICommand> DoubleClickCommandProperty =
            AvaloniaProperty.Register<GridView, ICommand>(nameof(DoubleClickCommand));

        /// <summary>
        /// Gets or sets the command to execute when a row is double clicked.
        /// </summary>
        public ICommand DoubleClickCommand
        {
            get { return GetValue(DoubleClickCommandProperty); }
            set { SetValue(DoubleClickCommandProperty, value); }
        }

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="CanReorder"/>
        /// </summary>
        public static readonly StyledProperty<bool> CanReorderProperty =
            AvaloniaProperty.Register<GridView, bool>(nameof(CanReorder));

        /// <summary>
        /// Gets or sets whether rows can be moved up and down.
        /// </summary>
        public bool CanReorder
        {
            get { return GetValue(CanReorderProperty); }
            set { SetValue(CanReorderProperty, value); }
        }

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="CanRemove"/>
        /// </summary>
        public static readonly StyledProperty<bool> CanRemoveProperty =
            AvaloniaProperty.Register<GridView, bool>(nameof(CanRemove));

        /// <summary>
        /// Gets or sets whether rows can be removed.
        /// </summary>
        public bool CanRemove
        {
            get { return GetValue(CanRemoveProperty); }
            set { SetValue(CanRemoveProperty, value); }
        }

        private bool HasCommands
        {
            get { return CanRemove || CanReorder; }
        }

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="CanAddRowsDynamically"/>
        /// </summary>
        public static readonly StyledProperty<bool> CanAddRowsDynamicallyProperty =
            AvaloniaProperty.Register<GridView, bool>(nameof(CanAddRowsDynamically));

        /// <summary>
        /// Gets or sets whether an "Add row" button is shown below the rows.
        /// </summary>
        public bool CanAddRowsDynamically
        {
            get { return GetValue(CanAddRowsDynamicallyProperty); }
            set { SetValue(CanAddRowsDynamicallyProperty, value); }
        }

        /// <summary>
        /// <see cref="AvaloniaProperty"/> for <see cref="GenerateDynamicRowMethod"/>
        /// </summary>
        public static readonly StyledProperty<Func<ModelBase>> GenerateDynamicRowMethodProperty =
            AvaloniaProperty.Register<GridView, Func<ModelBase>>(nameof(GenerateDynamicRowMethod));

        /// <summary>
        /// Gets or sets the method to call to create the model for a new row.
        /// </summary>
        public Func<ModelBase> GenerateDynamicRowMethod
        {
            get { return GetValue(GenerateDynamicRowMethodProperty); }
            set { SetValue(GenerateDynamicRowMethodProperty, value); }
        }

        /// <inheritdoc />
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == RowsProperty)
            {
                RegenerateRowViewModels();
            }
            else if (change.Property == RowViewModelsProperty)
            {
                var oldRows = change.OldValue as INotifyCollectionChanged;
                if (oldRows != null)
                    oldRows.CollectionChanged -= OnRowsCollectionChanged;

                BindRows();
            }
            else if (change.Property == ColumnsProperty ||
                     change.Property == CanReorderProperty ||
                     change.Property == CanRemoveProperty)
            {
                UpdateHeaders();
            }
        }

        private void AddRowButtonClick(object sender, RoutedEventArgs e)
        {
            var generate = GenerateDynamicRowMethod;
            if (generate == null || Columns == null)
                return;

            var model = generate();
            if (Rows != null)
                ((IList)Rows).Add(model);

            var rowViewModels = RowViewModels;
            if (rowViewModels == null)
                return;

            rowViewModels.Add(new GridRowViewModel(model, Columns, ModelBindingMode.TwoWay));
            FocusCell(rowViewModels.Count - 1, 0);
        }

        private void FocusCell(int rowIndex, int columnIndex)
        {
            // wait for the row container to be generated
            Dispatcher.UIThread.Post(() =>
            {
                var container = rowsList.ContainerFromIndex(rowIndex);
                var gridRow = container?.GetVisualDescendants().OfType<GridRow>().FirstOrDefault();
                if (gridRow == null)
                    return;

                var cell = gridRow.Children.FirstOrDefault(c => Grid.GetColumn(c) == columnIndex) ?? gridRow;
                var focusable = cell.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(c => c.Focusable && c.IsEffectivelyEnabled);
                (focusable ?? gridRow).Focus(NavigationMethod.Directional);
            }, DispatcherPriority.Loaded);
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Down && e.Key != Key.Up)
                return;

            // find the row and column containing the focused element
            var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;
            GridRow gridRow = null;
            int column = -1;
            for (var obj = focused; obj != null; obj = obj.GetVisualParent())
            {
                if (obj is GridRow row)
                {
                    gridRow = row;
                    break;
                }

                if (obj.GetVisualParent() is GridRow && obj is Control cell)
                    column = Grid.GetColumn(cell);
            }

            if (gridRow == null || column == -1)
                return;

            var index = RowViewModels.IndexOf(gridRow.DataContext as GridRowViewModel);
            if (index == -1)
                return;

            if (e.Key == Key.Up && index > 0)
                index--;
            else if (e.Key == Key.Down && index < RowViewModels.Count - 1)
                index++;
            else
                return;

            FocusCell(index, column);
            e.Handled = true;
        }
    }

    /// <summary>
    /// A single row of a <see cref="GridView"/>.
    /// </summary>
    internal class GridRow : Grid
    {
        public static readonly StyledProperty<GridView> OwnerProperty =
            AvaloniaProperty.Register<GridRow, GridView>(nameof(Owner));

        public GridView Owner
        {
            get { return GetValue(OwnerProperty); }
            set { SetValue(OwnerProperty, value); }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == OwnerProperty || change.Property == DataContextProperty)
            {
                var rowViewModel = DataContext as GridRowViewModel;
                if (Owner != null && rowViewModel != null && Children.Count == 0)
                    InitializeColumns(Owner, rowViewModel);
            }
        }

        public void InitializeColumns(GridView view, GridRowViewModel rowViewModel)
        {
            foreach (var column in view.Columns)
                ColumnDefinitions.Add(GridView.GenerateColumnDefinition(column));

            if (view.CanReorder || view.CanRemove)
                ColumnDefinitions.Add(new ColumnDefinition { SharedSizeGroup = "commands" });

            int i = 0;
            foreach (var column in view.Columns)
            {
                var cell = rowViewModel.Cells[i];
                if (cell == null)
                {
                    cell = column.CreateFieldViewModelInternal(rowViewModel);
                    rowViewModel.Cells[i] = cell;
                }

                var contentPresenter = new ContentPresenter();
                contentPresenter.Content = cell;
                Grid.SetColumn(contentPresenter, i);
                Children.Add(contentPresenter);
                i++;
            }

            if (view.CanReorder || view.CanRemove)
            {
                var commands = rowViewModel.Commands;
                if (commands == null)
                    commands = rowViewModel.Commands = new GridRowCommandsViewModel(view, rowViewModel);

                var contentPresenter = new ContentPresenter();
                contentPresenter.Content = commands;
                Grid.SetColumn(contentPresenter, i);
                Children.Add(contentPresenter);
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (e.ClickCount == 2 && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                var command = Owner?.DoubleClickCommand;
                if (command != null)
                {
                    var parameter = Owner.Rows != null ? ((GridRowViewModel)DataContext).Model : DataContext;
                    if (command.CanExecute(parameter))
                        command.Execute(parameter);
                }
            }

            base.OnPointerPressed(e);
        }
    }
}
