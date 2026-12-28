using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SourceGit.Models
{
    /// <summary>
    ///     Replaces the accent color of the application.
    /// </summary>
    public static class AccentColor
    {
        public const uint Default = 0xFFFF277E;

        /// <summary>
        ///     The color from theme overrides is used instead of `Default`.
        /// </summary>
        public static bool IsDefinedByTheme { get; set; } = false;

        /// <summary>
        ///     Must be called after other theme resources are changed, since the last dictionary wins. Pass 0 to use the default color.
        /// </summary>
        public static void Apply(Application app, uint value)
        {
            if (_resources != null)
            {
                app.Resources.MergedDictionaries.Remove(_resources);
                _resources = null;
            }

            if (value == 0)
            {
                if (IsDefinedByTheme)
                    return;

                value = Default;
            }

            var color = Color.FromUInt32(value | 0xFF000000);
            _resources = new ResourceDictionary
            {
                ["SystemAccentColor"] = color,
                ["SystemAccentColorDark1"] = Mix(color, Colors.Black, 0.15),
                ["SystemAccentColorDark2"] = Mix(color, Colors.Black, 0.3),
                ["SystemAccentColorDark3"] = Mix(color, Colors.Black, 0.45),
                ["SystemAccentColorLight1"] = Mix(color, Colors.White, 0.15),
                ["SystemAccentColorLight2"] = Mix(color, Colors.White, 0.3),
                ["SystemAccentColorLight3"] = Mix(color, Colors.White, 0.45),
            };

            // White text is unreadable on light colors.
            if ((0.299 * color.R + 0.587 * color.G + 0.114 * color.B) > 170)
                _resources["AccentButtonForeground"] = Brushes.Black;

            app.Resources.MergedDictionaries.Add(_resources);
        }

        private static Color Mix(Color from, Color to, double amount)
        {
            return Color.FromRgb(Lerp(from.R, to.R, amount), Lerp(from.G, to.G, amount), Lerp(from.B, to.B, amount));
        }

        private static byte Lerp(byte from, byte to, double amount)
        {
            return (byte)(from + (to - from) * amount);
        }

        private static ResourceDictionary _resources = null;
    }
}
