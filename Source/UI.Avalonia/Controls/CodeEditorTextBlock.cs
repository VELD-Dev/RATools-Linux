using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Jamiras.ViewModels.CodeEditor;

namespace Jamiras.Controls
{
    /// <summary>
    /// Renders a single line of <see cref="TextPiece"/>s for the <see cref="CodeEditorView"/>.
    /// </summary>
    public class CodeEditorTextBlock : Control
    {
        static CodeEditorTextBlock()
        {
            AffectsMeasure<CodeEditorTextBlock>(TextPiecesProperty, FontNameProperty, FontSizeProperty);
            AffectsRender<CodeEditorTextBlock>(ForegroundProperty);
        }

        /// <summary>
        /// Converts a font name (or comma-separated list of fallback names) to a <see cref="FontFamily"/>.
        /// </summary>
        public static readonly IValueConverter ToFontFamily = new FuncValueConverter<string, FontFamily>(
            name => String.IsNullOrEmpty(name) ? FontFamily.Default : new FontFamily(name));

        /// <summary>
        /// <see cref="StyledProperty{T}"/> for <see cref="TextPieces"/>.
        /// </summary>
        public static readonly StyledProperty<IEnumerable<TextPiece>> TextPiecesProperty =
            AvaloniaProperty.Register<CodeEditorTextBlock, IEnumerable<TextPiece>>(nameof(TextPieces));

        /// <summary>
        /// Gets or sets the pieces of text to render.
        /// </summary>
        public IEnumerable<TextPiece> TextPieces
        {
            get { return GetValue(TextPiecesProperty); }
            set { SetValue(TextPiecesProperty, value); }
        }

        /// <summary>
        /// <see cref="StyledProperty{T}"/> for <see cref="FontName"/>.
        /// </summary>
        public static readonly StyledProperty<string> FontNameProperty =
            AvaloniaProperty.Register<CodeEditorTextBlock, string>(nameof(FontName), EditorProperties.DefaultFontName);

        /// <summary>
        /// Gets or sets the name of the font (or a comma-separated list of fallback fonts).
        /// </summary>
        public string FontName
        {
            get { return GetValue(FontNameProperty); }
            set { SetValue(FontNameProperty, value); }
        }

        /// <summary>
        /// <see cref="StyledProperty{T}"/> for <see cref="FontSize"/>.
        /// </summary>
        public static readonly StyledProperty<double> FontSizeProperty =
            AvaloniaProperty.Register<CodeEditorTextBlock, double>(nameof(FontSize), 13.0);

        /// <summary>
        /// Gets or sets the size of the font.
        /// </summary>
        public double FontSize
        {
            get { return GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        /// <summary>
        /// <see cref="StyledProperty{T}"/> for <see cref="Foreground"/>.
        /// </summary>
        public static readonly StyledProperty<IBrush> ForegroundProperty =
            AvaloniaProperty.Register<CodeEditorTextBlock, IBrush>(nameof(Foreground), Brushes.Black);

        /// <summary>
        /// Gets or sets the brush used for pieces that don't specify their own.
        /// </summary>
        public IBrush Foreground
        {
            get { return GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        private struct RenderedPiece
        {
            public TextPiece Piece;
            public int Start;
            public double Left;
            public double Width;
        }

        private readonly List<RenderedPiece> _pieces = new List<RenderedPiece>();

        // the whole line is drawn as a single run so every glyph is positioned on the same grid.
        // drawing each piece separately at fractional offsets makes some of them look blurry.
        private FormattedText _text;
        private double _lineHeight;
        private double _baseline;

        private static readonly IPen ErrorPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(0xCC, 0xE8, 0x11, 0x23)), 1.0);

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            BuildPieces();

            double width = 0.0;
            if (_pieces.Count > 0)
            {
                var last = _pieces[_pieces.Count - 1];
                width = last.Left + last.Width;
            }

            return new Size(width, _lineHeight);
        }

        private void BuildPieces()
        {
            _pieces.Clear();
            _text = null;

            var typeface = new Typeface(new FontFamily(FontName ?? EditorProperties.DefaultFontName));
            var fontSize = FontSize;

            var metrics = new FormattedText("0", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, fontSize, null);
            _lineHeight = metrics.Height;
            _baseline = metrics.Baseline;

            var pieces = TextPieces;
            if (pieces == null)
                return;

            // the editor font is monospaced, so piece positions follow from their column
            var characterWidth = metrics.WidthIncludingTrailingWhitespace;

            // only generate enough pieces to fill any reasonably sized display
            var builder = new StringBuilder();
            foreach (var piece in pieces)
            {
                if (String.IsNullOrEmpty(piece.Text))
                    continue;

                _pieces.Add(new RenderedPiece
                {
                    Piece = piece,
                    Start = builder.Length,
                    Left = builder.Length * characterWidth,
                    Width = piece.Text.Length * characterWidth
                });
                builder.Append(piece.Text);

                if (builder.Length > 400)
                    break;
            }

            if (builder.Length > 0)
                _text = new FormattedText(builder.ToString(), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, fontSize, null);
        }

        /// <inheritdoc/>
        public override void Render(DrawingContext context)
        {
            if (_text == null)
                return;

            var foreground = Foreground;
            foreach (var piece in _pieces)
                _text.SetForegroundBrush(piece.Piece.Foreground ?? foreground, piece.Start, piece.Piece.Text.Length);

            context.DrawText(_text, new Point(0, 0));

            foreach (var piece in _pieces)
            {
                if (piece.Piece.IsError)
                    DrawWavyLine(context, piece.Left, piece.Left + piece.Width, _baseline + 2);
            }
        }

        private static void DrawWavyLine(DrawingContext context, double left, double right, double top)
        {
            const double Period = 4.0;
            const double Amplitude = 1.5;

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(new Point(left, top + Amplitude), false);
                bool up = true;
                for (double x = left + Period / 2; x <= right; x += Period / 2)
                {
                    ctx.LineTo(new Point(x, up ? top : top + Amplitude));
                    up = !up;
                }
                ctx.EndFigure(false);
            }

            context.DrawGeometry(null, ErrorPen, geometry);
        }

        /// <inheritdoc/>
        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            var x = e.GetPosition(this).X;
            string toolTip = null;
            foreach (var piece in _pieces)
            {
                if (x >= piece.Left && x < piece.Left + piece.Width)
                {
                    toolTip = piece.Piece.ToolTip;
                    break;
                }
            }

            ToolTip.SetTip(this, String.IsNullOrEmpty(toolTip) ? null : toolTip);
        }
    }
}
