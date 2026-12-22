using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace SourceGit.Views
{
    /// <summary>
    ///     Shows a color and opens `ColorPalette` in a flyout to change it. To use it, just bind `Value` (ARGB, always opaque).
    /// </summary>
    public partial class ColorButton : UserControl
    {
        public static readonly DirectProperty<ColorButton, uint> ValueProperty =
            AvaloniaProperty.RegisterDirect<ColorButton, uint>(
                nameof(Value),
                static o => o.Value,
                static (o, v) => o.Value = v,
                defaultBindingMode: BindingMode.TwoWay);

        public uint Value
        {
            get => _value;
            set => SetAndRaise(ValueProperty, ref _value, value | 0xFF000000);
        }

        public ColorButton()
        {
            InitializeComponent();
            UpdatePreview();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ValueProperty)
                UpdatePreview();
        }

        private void UpdatePreview()
        {
            Preview.Background = new SolidColorBrush(Color.FromUInt32(_value));
        }

        private void OnPreviewPressed(object sender, PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                OpenPalette();
                e.Handled = true;
            }
        }

        private void OnChangeClicked(object sender, RoutedEventArgs e)
        {
            OpenPalette();
            e.Handled = true;
        }

        private void OpenPalette()
        {
            var palette = new ColorPalette() { Value = _value };
            palette.PropertyChanged += (_, e) =>
            {
                if (e.Property == ColorPalette.ValueProperty)
                    Value = palette.Value;
            };

            var flyout = new Flyout() { Content = palette, Placement = PlacementMode.BottomEdgeAlignedLeft };
            flyout.ShowAt(Preview);
        }

        private uint _value = 0xFF000000;
    }
}
