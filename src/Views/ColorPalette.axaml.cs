using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace SourceGit.Views
{
    /// <summary>
    ///     Selects any color with a spectrum or its HEX code. To use it, just bind `Value` (ARGB, always opaque).
    /// </summary>
    public partial class ColorPalette : UserControl
    {
        public static readonly DirectProperty<ColorPalette, uint> ValueProperty =
            AvaloniaProperty.RegisterDirect<ColorPalette, uint>(
                nameof(Value),
                static o => o.Value,
                static (o, v) => o.Value = v,
                defaultBindingMode: BindingMode.TwoWay);

        public uint Value
        {
            get => _value;
            set => SetAndRaise(ValueProperty, ref _value, value | 0xFF000000);
        }

        public ColorPalette()
        {
            InitializeComponent();
            UpdateDisplay();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ValueProperty)
                UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            Preview.Background = new SolidColorBrush(Color.FromUInt32(_value));

            // Do not touch the text while the user is typing the same color.
            if (!TryParse(HexBox.Text, true, out var typed) || typed != _value)
                HexBox.Text = Format(_value);
        }

        private void OnHexChanged(object sender, TextChangedEventArgs e)
        {
            if (TryParse(HexBox.Text, false, out var color))
                Value = color;
        }

        private void OnHexKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ApplyHex();
                e.Handled = true;
            }
        }

        private void OnHexLostFocus(object sender, RoutedEventArgs e)
        {
            ApplyHex();
        }

        private void ApplyHex()
        {
            if (TryParse(HexBox.Text, true, out var color))
                Value = color;

            // Restore the text if it was wrong.
            HexBox.Text = Format(_value);
        }

        private static string Format(uint value)
        {
            return $"#{value & 0xFFFFFF:X6}";
        }

        private static bool TryParse(string text, bool allowShort, out uint color)
        {
            color = 0;

            var hex = (text ?? string.Empty).Trim().TrimStart('#');
            if (allowShort && hex.Length == 3)
                hex = $"{hex[0]}{hex[0]}{hex[1]}{hex[1]}{hex[2]}{hex[2]}";

            if (hex.Length != 6 || !uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out color))
                return false;

            color |= 0xFF000000;
            return true;
        }

        private uint _value = 0xFF000000;
    }
}
