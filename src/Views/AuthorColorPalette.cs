using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace SourceGit.Views
{
    /// <summary>
    ///     Fixed colors for the frame of an author.
    /// </summary>
    public class AuthorColorPalette : StackPanel
    {
        // Null removes the frame.
        public event Action<uint?> Selected;

        protected override Type StyleKeyOverride => typeof(StackPanel);

        public AuthorColorPalette(uint? current)
        {
            Orientation = Orientation.Vertical;

            var grid = new UniformGrid() { Columns = COLORS.Length, Rows = SHADES.Length };
            foreach (var shade in SHADES)
            {
                foreach (var color in COLORS)
                    grid.Children.Add(CreateCell(Darken(color, shade), current));
            }

            Children.Add(grid);

            if (current != null)
            {
                var remove = new Button()
                {
                    Content = App.Text("CommitDetail.Info.MarkAuthor.Remove"),
                    Margin = new Thickness(0, 8, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                };
                remove.Classes.Add("flat");
                remove.Click += (_, e) =>
                {
                    Selected?.Invoke(null);
                    e.Handled = true;
                };
                Children.Add(remove);
            }
        }

        private Border CreateCell(uint color, uint? current)
        {
            var cell = new Border()
            {
                Width = 22,
                Height = 20,
                Padding = new Thickness(2),
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = new Border()
                {
                    CornerRadius = new CornerRadius(2),
                    Background = new ImmutableSolidColorBrush(color),
                },
            };

            if (color == current)
                cell[!Border.BorderBrushProperty] = this.GetResourceObservable("Brush.FG1").ToBinding();

            cell.PointerEntered += (_, _) => cell.Opacity = 0.7;
            cell.PointerExited += (_, _) => cell.Opacity = 1;
            cell.PointerPressed += (_, e) =>
            {
                e.Handled = true;
                if (e.GetCurrentPoint(cell).Properties.IsLeftButtonPressed)
                    Selected?.Invoke(color);
            };

            return cell;
        }

        private static uint Darken(uint color, double shade)
        {
            var c = Color.FromUInt32(color);
            return Color.FromRgb((byte)(c.R * shade), (byte)(c.G * shade), (byte)(c.B * shade)).ToUInt32();
        }

        private static readonly double[] SHADES = [1, 0.75, 0.55, 0.38];

        private static readonly uint[] COLORS =
        [
            0xFFF03C14, 0xFFFF9B1E, 0xFFD7CD19, 0xFF82CD1E, 0xFF1EC828, 0xFF1ECD82,
            0xFF14D2C8, 0xFF1EB4FA, 0xFF3C78E6, 0xFF6446E1, 0xFFAA2DE1, 0xFFE614D2,
        ];
    }
}
