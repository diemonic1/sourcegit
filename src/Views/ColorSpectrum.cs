using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace SourceGit.Views
{
    /// <summary>
    ///     A field to select saturation and brightness with a strip of hues below. Used by `ColorPalette`.
    /// </summary>
    public class ColorSpectrum : Control
    {
        public static readonly DirectProperty<ColorSpectrum, uint> ValueProperty =
            AvaloniaProperty.RegisterDirect<ColorSpectrum, uint>(
                nameof(Value),
                static o => o.Value,
                static (o, v) => o.Value = v,
                defaultBindingMode: BindingMode.TwoWay);

        public uint Value
        {
            get => _value;
            set
            {
                if (SetAndRaise(ValueProperty, ref _value, value) && !_isSelecting)
                {
                    var hsv = Color.FromUInt32(value).ToHsv();

                    // Hue is unknown for gray colors, and saturation is unknown for the black one. Keep the old values.
                    if (hsv.S > 0 && hsv.V > 0)
                        _hue = hsv.H;
                    if (hsv.V > 0)
                        _saturation = hsv.S;
                    _brightness = hsv.V;
                    InvalidateVisual();
                }
            }
        }

        public ColorSpectrum()
        {
            Cursor = new Cursor(StandardCursorType.Cross);
            ClipToBounds = false;
        }

        public override void Render(DrawingContext context)
        {
            var field = FieldRect;
            context.DrawRectangle(new SolidColorBrush(new HsvColor(1, _hue, 1, 1).ToRgb()), null, field, 4, 4);
            context.DrawRectangle(WHITE_TO_RIGHT, null, field, 4, 4);
            context.DrawRectangle(BLACK_TO_TOP, null, field, 4, 4);

            var strip = StripRect;
            context.DrawRectangle(HUES, null, strip, 4, 4);

            var color = new HsvColor(1, _hue, _saturation, _brightness).ToRgb();
            var center = new Point(field.X + field.Width * _saturation, field.Y + field.Height * (1 - _brightness));
            context.DrawEllipse(new SolidColorBrush(color), OUTER, center, 7, 7);
            context.DrawEllipse(null, INNER, center, 6, 6);

            var x = strip.X + strip.Width * _hue / 360.0;
            var thumb = new Rect(x - 4, strip.Y - 2, 8, strip.Height + 4);
            context.DrawRectangle(new SolidColorBrush(new HsvColor(1, _hue, 1, 1).ToRgb()), OUTER, thumb, 3, 3);
            context.DrawRectangle(null, INNER, thumb.Deflate(1), 2, 2);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            _isDragging = true;
            _isHueDragging = e.GetPosition(this).Y > FieldRect.Bottom + GAP * 0.5;
            e.Pointer.Capture(this);
            Select(e.GetPosition(this));
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            if (_isDragging)
            {
                Select(e.GetPosition(this));
                e.Handled = true;
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _isDragging = false;
            e.Pointer.Capture(null);
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            _isDragging = false;
        }

        private void Select(Point pos)
        {
            var field = FieldRect;
            var x = Math.Clamp((pos.X - field.X) / Math.Max(1, field.Width), 0, 1);

            if (_isHueDragging)
            {
                _hue = Math.Min(x * 360, 359.99);
            }
            else
            {
                _saturation = x;
                _brightness = 1 - Math.Clamp((pos.Y - field.Y) / Math.Max(1, field.Height), 0, 1);
            }

            _isSelecting = true;
            Value = new HsvColor(1, _hue, _saturation, _brightness).ToRgb().ToUInt32();
            _isSelecting = false;
            InvalidateVisual();
        }

        private Rect FieldRect => new(0, 0, Bounds.Width, Math.Max(0, Bounds.Height - STRIP - GAP));
        private Rect StripRect => new(0, Math.Max(0, Bounds.Height - STRIP), Bounds.Width, STRIP);

        private static LinearGradientBrush CreateGradient(RelativePoint end, params Color[] colors)
        {
            var brush = new LinearGradientBrush()
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = end,
            };

            for (var i = 0; i < colors.Length; i++)
                brush.GradientStops.Add(new GradientStop(colors[i], i / (colors.Length - 1.0)));

            return brush;
        }

        private const double STRIP = 16;
        private const double GAP = 10;

        private static readonly RelativePoint RIGHT = new(1, 0, RelativeUnit.Relative);
        private static readonly RelativePoint BOTTOM = new(0, 1, RelativeUnit.Relative);
        private static readonly IBrush WHITE_TO_RIGHT = CreateGradient(RIGHT, Colors.White, Color.FromArgb(0, 255, 255, 255));
        private static readonly IBrush BLACK_TO_TOP = CreateGradient(BOTTOM, Color.FromArgb(0, 0, 0, 0), Colors.Black);
        private static readonly IBrush HUES = CreateGradient(RIGHT, Colors.Red, Colors.Yellow, Colors.Lime, Colors.Cyan, Colors.Blue, Colors.Magenta, Colors.Red);
        private static readonly Pen OUTER = new(new SolidColorBrush(Colors.Black, 0.6));
        private static readonly Pen INNER = new(Brushes.White, 1.5);

        private uint _value = 0;
        private double _hue = 0;
        private double _saturation = 0;
        private double _brightness = 0;
        private bool _isSelecting = false;
        private bool _isDragging = false;
        private bool _isHueDragging = false;
    }
}
