using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Jamiras.DataModels;
using Jamiras.ViewModels.CodeEditor;

namespace Jamiras.Controls
{
    /// <summary>
    /// View for a <see cref="CodeEditorViewModel"/>.
    /// </summary>
    public partial class CodeEditorView : UserControl
    {
        /// <summary>
        /// Converts a number to <c>true</c> if it's not zero.
        /// </summary>
        public static readonly IValueConverter IsNonZero = new FuncValueConverter<int, bool>(i => i != 0);

        public CodeEditorView()
        {
            InitializeComponent();

            linesScrollViewer.ScrollChanged += OnLinesScrollChanged;
            lineNumbersScrollViewer.ScrollChanged += OnLineNumbersScrollChanged;
        }

        // scroll offsets are kept in lines on the view model so they survive the view being recreated
        private static readonly ModelProperty EditorScrollOffsetProperty = ModelProperty.Register(typeof(CodeEditorView), null, typeof(double), 0.0);
        private static readonly ModelProperty HorizontalScrollOffsetProperty = ModelProperty.Register(typeof(CodeEditorView), null, typeof(double), 0.0);

        private double LineHeight
        {
            get
            {
                var height = (ViewModel != null) ? ViewModel.Resources.CharacterHeight : 0;
                return (height > 0) ? height : 16.0;
            }
        }

        /// <inheritdoc/>
        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);

            UpdateVisibleLineCount();
            RestoreScrollOffset();
            EnsureCursorVisible();

            if (ViewModel != null && ViewModel.IsCenterOnLineRequested)
                CenterOnLine();
        }

        /// <inheritdoc/>
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            ViewModel = DataContext as CodeEditorViewModel;
        }

        private CodeEditorViewModel ViewModel
        {
            get { return _viewModel; }
            set
            {
                if (!ReferenceEquals(value, _viewModel))
                {
                    if (_viewModel != null)
                    {
                        _viewModel.RemovePropertyChangedHandler(CodeEditorViewModel.CursorLineProperty, OnCursorLineChanged);
                        _viewModel.RemovePropertyChangedHandler(CodeEditorViewModel.CursorColumnProperty, OnCursorColumnChanged);
                        _viewModel.RemovePropertyChangedHandler(CodeEditorViewModel.IsToolWindowVisibleProperty, OnIsToolWindowVisibleChanged);
                        _viewModel.RemovePropertyChangedHandler(CodeEditorViewModel.IsCenterOnLineRequestedProperty, OnIsCenterOnLineRequestedChanged);
                    }

                    _viewModel = value;

                    if (_viewModel != null)
                    {
                        _viewModel.AddPropertyChangedHandler(CodeEditorViewModel.CursorLineProperty, OnCursorLineChanged);
                        _viewModel.AddPropertyChangedHandler(CodeEditorViewModel.CursorColumnProperty, OnCursorColumnChanged);
                        _viewModel.AddPropertyChangedHandler(CodeEditorViewModel.IsToolWindowVisibleProperty, OnIsToolWindowVisibleChanged);
                        _viewModel.AddPropertyChangedHandler(CodeEditorViewModel.IsCenterOnLineRequestedProperty, OnIsCenterOnLineRequestedChanged);

                        // wait for the new lines to be laid out before scrolling to them
                        Dispatcher.UIThread.Post(() =>
                        {
                            UpdateVisibleLineCount();
                            RestoreScrollOffset();
                            EnsureCursorVisible();
                        }, DispatcherPriority.Background);
                    }
                }
            }
        }
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private CodeEditorViewModel _viewModel;

        private bool _isSyncingScroll;

        private void RestoreScrollOffset()
        {
            if (!IsLoaded || ViewModel == null)
                return;

            var scrollOffset = (double)ViewModel.GetValue(EditorScrollOffsetProperty);
            var horizontalOffset = (double)ViewModel.GetValue(HorizontalScrollOffsetProperty);
            linesScrollViewer.Offset = new Vector(horizontalOffset, scrollOffset * LineHeight);
            UpdateVisibleLines(scrollOffset);
        }

        private void UpdateVisibleLines(double scrollOffset)
        {
            int firstLine = Math.Max(0, (int)Math.Floor(scrollOffset));
            int lastLine = Math.Min(ViewModel.LineCount, firstLine + ViewModel.VisibleLines);

            for (int i = 0; i < firstLine; i++)
                ViewModel.Lines[i].IsVisible = false;
            for (int i = firstLine; i < lastLine; i++)
                ViewModel.Lines[i].IsVisible = true;
            for (int i = lastLine; i < ViewModel.LineCount; i++)
                ViewModel.Lines[i].IsVisible = false;
        }

        private void UpdateVisibleLineCount()
        {
            if (ViewModel == null)
                return;

            var visibleLines = (int)(linesScrollViewer.Viewport.Height / LineHeight);
            if (visibleLines != ViewModel.VisibleLines)
            {
                ViewModel.VisibleLines = visibleLines;
                UpdateVisibleLines((double)ViewModel.GetValue(EditorScrollOffsetProperty));
            }
        }

        private void OnLinesScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.ViewportDelta.Y != 0)
                UpdateVisibleLineCount();

            var offset = linesScrollViewer.Offset;
            if (ViewModel != null)
            {
                var lineOffset = offset.Y / LineHeight;
                ViewModel.SetValueCore(EditorScrollOffsetProperty, lineOffset);
                ViewModel.SetValueCore(HorizontalScrollOffsetProperty, offset.X);
                if (e.OffsetDelta.Y != 0)
                    UpdateVisibleLines(lineOffset);
            }

            SyncScroll(lineNumbersScrollViewer, offset.Y);
        }

        private void OnLineNumbersScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            SyncScroll(linesScrollViewer, lineNumbersScrollViewer.Offset.Y);
        }

        private void SyncScroll(ScrollViewer target, double verticalOffset)
        {
            if (_isSyncingScroll || target.Offset.Y == verticalOffset)
                return;

            _isSyncingScroll = true;
            try
            {
                target.Offset = new Vector(target.Offset.X, verticalOffset);
            }
            finally
            {
                _isSyncingScroll = false;
            }
        }

        private void OnCursorLineChanged(object sender, ModelPropertyChangedEventArgs e)
        {
            EnsureCursorVisible();
        }

        private void OnCursorColumnChanged(object sender, ModelPropertyChangedEventArgs e)
        {
            EnsureCursorVisible();
        }

        private void OnIsToolWindowVisibleChanged(object sender, ModelPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue == false)
                Focus();
        }

        private void OnIsCenterOnLineRequestedChanged(object sender, ModelPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue == true)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (IsLoaded)
                        CenterOnLine();
                }, DispatcherPriority.Background);
            }
        }

        private void CenterOnLine()
        {
            var lineHeight = LineHeight;
            var visibleLines = (int)(linesScrollViewer.Viewport.Height / lineHeight);
            var newOffset = Math.Max(0, ViewModel.CursorLine - 1 - visibleLines / 2) * lineHeight;
            linesScrollViewer.Offset = new Vector(linesScrollViewer.Offset.X, newOffset);
            ViewModel.IsCenterOnLineRequested = false;
        }

        private void EnsureCursorVisible()
        {
            // if center on line is requested, it takes precedence.
            if (ViewModel == null || ViewModel.IsCenterOnLineRequested)
                return;

            // do this asynchronously in case the cursor position is being updated rapidly,
            // and so the layout has a chance to account for any newly added lines.
            Dispatcher.UIThread.Post(() =>
            {
                if (!IsLoaded || ViewModel == null || ViewModel.CursorLine < 1)
                    return;

                var lineHeight = LineHeight;
                var viewport = linesScrollViewer.Viewport;
                var offset = linesScrollViewer.Offset;

                var top = (ViewModel.CursorLine - 1) * lineHeight;
                var y = offset.Y;
                if (top < y)
                    y = top;
                else if (top + lineHeight > y + viewport.Height)
                    y = top + lineHeight - viewport.Height;

                var x = offset.X;
                var cursorLine = ViewModel.Lines[ViewModel.CursorLine - 1];
                var text = cursorLine.Text ?? String.Empty;
                var column = Math.Min(ViewModel.CursorColumn - 1, text.Length);
                if (column >= 0)
                {
                    var margin = ViewModel.Resources.CharacterWidth * 4;
                    var left = ViewModel.Resources.GetPixelWidth(text, 0, column);
                    if (left < x)
                        x = Math.Max(0, left - margin);
                    else if (left + margin > x + viewport.Width)
                        x = left + margin - viewport.Width;
                }

                if (x != offset.X || y != offset.Y)
                    linesScrollViewer.Offset = new Vector(x, y);
            }, DispatcherPriority.Background);
        }

        private bool IsInToolWindow(object element)
        {
            if (ViewModel == null || !ViewModel.IsToolWindowVisible)
                return false;

            var visual = element as Visual;
            return visual != null && toolWindow.IsVisualAncestorOf(visual);
        }

        private bool IsCursorInToolWindow()
        {
            var focusManager = TopLevel.GetTopLevel(this)?.FocusManager;
            return IsInToolWindow(focusManager?.GetFocusedElement());
        }

        private static bool IsInScrollBar(object element)
        {
            var visual = element as Visual;
            return visual != null && (visual is ScrollBar || visual.FindAncestorOfType<ScrollBar>() != null);
        }

        /// <summary>
        /// Gets the line at the provided position, or <c>null</c> if the position is after the last line.
        /// </summary>
        private LineViewModel GetLine(PointerEventArgs e)
        {
            var y = e.GetPosition(lines).Y;
            var index = (int)Math.Floor(y / LineHeight);
            if (index < 0)
                index = 0;
            if (index >= ViewModel.LineCount)
                return null;

            return ViewModel.Lines[index];
        }

        private int GetColumn(LineViewModel line, PointerEventArgs e)
        {
            // the line template has a 4 pixel left margin
            var x = e.GetPosition(lines).X - 4;
            return ViewModel.Resources.GetNearestCharacterIndex(line.Text ?? String.Empty, Math.Max(0, x));
        }

        private bool IsOverLineNumbers(PointerEventArgs e)
        {
            var x = e.GetPosition(lineNumbersScrollViewer).X;
            return x >= 0 && x < lineNumbersScrollViewer.Bounds.Width;
        }

        private bool _isSelecting;
        private bool _lineSelectionMode;

        /// <inheritdoc/>
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (ViewModel == null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;
            if (IsInToolWindow(e.Source) || IsInScrollBar(e.Source))
                return;

            var line = GetLine(e);
            if (e.ClickCount == 2)
            {
                if (line != null)
                    ViewModel.HighlightWordAt(line.Line, GetColumn(line, e));

                _isSelecting = false;
            }
            else if (line != null)
            {
                var moveCursorFlags = ((e.KeyModifiers & KeyModifiers.Shift) != 0) ? CodeEditorViewModel.MoveCursorFlags.Highlighting : CodeEditorViewModel.MoveCursorFlags.None;
                if (moveCursorFlags == CodeEditorViewModel.MoveCursorFlags.None && IsOverLineNumbers(e))
                {
                    ViewModel.MoveCursorTo(line.Line, 1, moveCursorFlags);
                    ViewModel.MoveCursorTo(line.Line + 1, 1, CodeEditorViewModel.MoveCursorFlags.Highlighting);
                    _lineSelectionMode = true;
                }
                else
                {
                    ViewModel.MoveCursorTo(line.Line, GetColumn(line, e), moveCursorFlags);
                    _lineSelectionMode = false;
                }

                _isSelecting = true;
                e.Pointer.Capture(this);
            }

            Focus();
            e.Handled = true;
        }

        /// <inheritdoc/>
        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            if (!_isSelecting || ViewModel == null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            var line = GetLine(e);
            if (line == null)
            {
                ViewModel.MoveCursorTo(ViewModel.LineCount, Int32.MaxValue, CodeEditorViewModel.MoveCursorFlags.Highlighting);
            }
            else if (_lineSelectionMode)
            {
                var selection = ViewModel.GetSelection();
                if (line.Line < selection.Start.Line)
                {
                    if (selection.Start.Column == 1)
                    {
                        var startLine = ViewModel.Lines[selection.Start.Line - 1];
                        ViewModel.MoveCursorTo(selection.Start.Line, startLine.LineLength + 1, CodeEditorViewModel.MoveCursorFlags.None);
                    }

                    ViewModel.MoveCursorTo(line.Line, 1, CodeEditorViewModel.MoveCursorFlags.Highlighting);
                }
                else
                {
                    if (selection.Start.Column != 1)
                        ViewModel.MoveCursorTo(selection.Start.Line, 1, CodeEditorViewModel.MoveCursorFlags.None);

                    ViewModel.MoveCursorTo(line.Line + 1, 1, CodeEditorViewModel.MoveCursorFlags.Highlighting);
                }
            }
            else
            {
                ViewModel.MoveCursorTo(line.Line, GetColumn(line, e), CodeEditorViewModel.MoveCursorFlags.Highlighting);
            }
        }

        /// <inheritdoc/>
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            if (_isSelecting)
            {
                _isSelecting = false;
                e.Pointer.Capture(null);
            }
        }

        /// <inheritdoc/>
        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            _isSelecting = false;
        }

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (ViewModel != null)
            {
                if (IsCursorInToolWindow())
                {
                    if (ViewModel.ToolWindow.HandleKey(e.Key, e.KeyModifiers, e.KeySymbol))
                    {
                        e.Handled = true;
                        return;
                    }
                }
                else
                {
                    if (ViewModel.HandleKey(e.Key, e.KeyModifiers, e.KeySymbol))
                    {
                        e.Handled = true;
                        return;
                    }
                }
            }

            base.OnKeyDown(e);
        }
    }
}
