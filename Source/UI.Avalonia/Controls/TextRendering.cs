using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Jamiras.Controls
{
    /// <summary>
    /// Configures how text is rasterized throughout the application.
    /// </summary>
    public static class TextRendering
    {
        /// <summary>
        /// Renders text with subpixel antialiasing and light hinting (the usual desktop defaults),
        /// with baselines snapped to whole pixels. Avalonia's default grayscale antialiasing with
        /// unaligned baselines makes small text look blurry, particularly on Linux.
        /// </summary>
        /// <remarks>
        /// Applied to every <see cref="TopLevel"/> as it loads so popups, menus and tool tips are included.
        /// </remarks>
        public static void UseCrispText()
        {
            if (_registered)
                return;

            _registered = true;
            Control.LoadedEvent.AddClassHandler<TopLevel>(OnTopLevelLoaded, RoutingStrategies.Direct);
        }

        private static bool _registered;

        private static void OnTopLevelLoaded(TopLevel topLevel, RoutedEventArgs e)
        {
            TextOptions.SetTextRenderingMode(topLevel, TextRenderingMode.SubpixelAntialias);
            TextOptions.SetTextHintingMode(topLevel, TextHintingMode.Light);
            TextOptions.SetBaselinePixelAlignment(topLevel, BaselinePixelAlignment.Aligned);
        }
    }
}
