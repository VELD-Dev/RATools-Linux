using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using System;

namespace RATools.Services
{
    /// <summary>
    /// Publishes the <see cref="Theme"/> colors as application resources so views can use them with
    /// <c>{DynamicResource Theme[Color]Brush}</c>, e.g. <c>ThemeBackgroundBrush</c>.
    /// </summary>
    public static class ThemeResources
    {
        public static void Attach(Application application)
        {
            _application = application;

            foreach (Theme.Color color in Enum.GetValues(typeof(Theme.Color)))
            {
                if (color != Theme.Color.None)
                    Update(color, Theme.GetColor(color));
            }

            Theme.ColorChanged += (o, e) => Update(e.Color, e.NewValue);
        }

        private static Application _application;

        // Fluent theme resources overridden so the navigation tree and the scroll bars use the editor colors.
        private static readonly string[] BackgroundKeys = { "TreeViewItemBackground" };
        private static readonly string[] ForegroundKeys =
        {
            "TreeViewItemForeground", "TreeViewItemForegroundPointerOver", "TreeViewItemForegroundPressed",
            "TreeViewItemForegroundSelected", "TreeViewItemForegroundSelectedPointerOver", "TreeViewItemForegroundSelectedPressed",
        };
        private static readonly string[] SelectionKeys =
        {
            "TreeViewItemBackgroundSelected", "TreeViewItemBackgroundSelectedPointerOver", "TreeViewItemBackgroundSelectedPressed",
            "TreeViewItemBackgroundPressed",
        };
        private static readonly string[] ScrollBarBackgroundKeys =
        {
            "ScrollBarBackground", "ScrollBarBackgroundPointerOver", "ScrollBarTrackFill", "ScrollBarTrackFillPointerOver",
            "ScrollBarButtonBackground", "ScrollBarButtonBackgroundPointerOver",
        };
        private static readonly string[] ScrollBarForegroundKeys =
        {
            "ScrollBarPanningThumbBackground", "ScrollBarThumbFillPointerOver", "ScrollBarThumbFillPressed",
            "ScrollBarButtonArrowForeground", "ScrollBarButtonArrowForegroundPointerOver", "ScrollBarButtonArrowForegroundPressed",
        };
        private static readonly string[] ScrollBarForegroundColorKeys =
        {
            "ScrollBarThumbBackgroundColor", "ScrollBarPanningThumbBackgroundColor",
        };

        private static void SetBrushes(string[] keys, Color value)
        {
            var brush = new SolidColorBrush(value);
            foreach (var key in keys)
                _application.Resources[key] = brush;
        }

        public static string GetResourceKey(Theme.Color color)
        {
            return "Theme" + color.ToString() + "Brush";
        }

        private static void Update(Theme.Color color, Color value)
        {
            _application.Resources[GetResourceKey(color)] = new SolidColorBrush(value);

            switch (color)
            {
                case Theme.Color.Background:
                    SetBrushes(BackgroundKeys, value);
                    break;
                case Theme.Color.Foreground:
                    SetBrushes(ForegroundKeys, value);
                    break;
                case Theme.Color.EditorSelection:
                    SetBrushes(SelectionKeys, value);
                    _application.Resources["TreeViewItemBackgroundPointerOver"] = new SolidColorBrush(value, 0.5);
                    break;
                case Theme.Color.ScrollBarBackground:
                    SetBrushes(ScrollBarBackgroundKeys, value);
                    break;
                case Theme.Color.ScrollBarForeground:
                    SetBrushes(ScrollBarForegroundKeys, value);
                    foreach (var key in ScrollBarForegroundColorKeys)
                        _application.Resources[key] = value;
                    break;
            }

            // match the Fluent light/dark variant to the editor background so menus,
            // dialogs and scroll bars fit with the editor colors.
            if (color == Theme.Color.Background)
            {
                var luminance = (0.299 * value.R + 0.587 * value.G + 0.114 * value.B) / 255.0;
                _application.RequestedThemeVariant = (luminance < 0.5) ? ThemeVariant.Dark : ThemeVariant.Light;
            }
        }
    }
}
