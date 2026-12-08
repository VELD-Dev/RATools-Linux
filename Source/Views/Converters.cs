using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RATools.ViewModels;
using System;
using System.Collections.Generic;

namespace RATools.Views
{
    /// <summary>
    /// Value converters shared by the views.
    /// </summary>
    public static class Converters
    {
        /// <summary>
        /// Loads an image from an avares:// URI. Images are cached, as the same few icons are used over and over.
        /// </summary>
        public static readonly IValueConverter Image = new FuncValueConverter<string, IImage>(LoadImage);

        private static readonly Dictionary<string, IImage> _images = new Dictionary<string, IImage>();

        private static IImage LoadImage(string uri)
        {
            if (String.IsNullOrEmpty(uri))
                return null;

            IImage image;
            if (!_images.TryGetValue(uri, out image))
            {
                var assetUri = new Uri(uri);
                image = AssetLoader.Exists(assetUri) ? new Bitmap(AssetLoader.Open(assetUri)) : null;
                _images[uri] = image;
            }

            return image;
        }

        /// <summary>
        /// Converts a number to <c>true</c> if it's not zero.
        /// </summary>
        public static readonly IValueConverter IsNonZero = new FuncValueConverter<object, bool>(v => v != null && System.Convert.ToDouble(v) != 0.0);

        public static readonly IValueConverter FullOpacityIfNonZero = new FuncValueConverter<object, double>(v => IsNonZero.Convert(v, typeof(bool), null, null) is true ? 1.0 : 0.4);

        public static readonly IValueConverter WithTicketsTooltip = new FuncValueConverter<bool, string>(v => v
            ? "Select only achievements with open tickets"
            : "UserName and Web API Key must be provided to view ticket information");

        public static readonly IValueConverter ItalicIfTrue = new FuncValueConverter<bool, FontStyle>(v => v ? FontStyle.Italic : FontStyle.Normal);

        /// <summary>
        /// Converts a value to <c>true</c> if its string representation matches the converter parameter.
        /// </summary>
        public static readonly IValueConverter IsEqual = new FuncValueConverter<object, object, bool>(
            (v, p) => String.Equals(v?.ToString(), p?.ToString(), StringComparison.Ordinal));

        /// <summary>
        /// Converts a value to <c>true</c> if its string representation doesn't match the converter parameter.
        /// </summary>
        public static readonly IValueConverter IsNotEqual = new FuncValueConverter<object, object, bool>(
            (v, p) => !String.Equals(v?.ToString(), p?.ToString(), StringComparison.Ordinal));

        /// <summary>
        /// Converts a <see cref="GeneratedCompareState"/> to the glyph shown next to a navigation node.
        /// </summary>
        public static readonly IValueConverter CompareStateGlyph = new FuncValueConverter<GeneratedCompareState, string>(state =>
        {
            switch (state)
            {
                case GeneratedCompareState.NotGenerated: return "◖";
                case GeneratedCompareState.GeneratedOnly: return "○";
                case GeneratedCompareState.LocalDiffers: return "⯃";
                case GeneratedCompareState.PublishedDiffers: return "◐";
                case GeneratedCompareState.Invalid: return "△";
                default: return null;
            }
        });
    }
}
