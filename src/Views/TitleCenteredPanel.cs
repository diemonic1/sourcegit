using System;

using Avalonia;
using Avalonia.Controls;

namespace SourceGit.Views
{
    /// <summary>
    ///     Horizontal list of buttons with a title among them. The title is always in the center of the panel, buttons
    ///     are placed next to it on both sides. When there is not enough space, the title is shrunk first and then the buttons.
    /// </summary>
    public class TitleCenteredPanel : Panel
    {
        public static readonly StyledProperty<double> ItemWidthProperty =
            AvaloniaProperty.Register<TitleCenteredPanel, double>(nameof(ItemWidth), 40);

        public double ItemWidth
        {
            get => GetValue(ItemWidthProperty);
            set => SetValue(ItemWidthProperty, value);
        }

        public static readonly StyledProperty<double> SpacingProperty =
            AvaloniaProperty.Register<TitleCenteredPanel, double>(nameof(Spacing), 12);

        // Between the title and buttons.
        public double Spacing
        {
            get => GetValue(SpacingProperty);
            set => SetValue(SpacingProperty, value);
        }

        public static readonly StyledProperty<double> MinTitleWidthProperty =
            AvaloniaProperty.Register<TitleCenteredPanel, double>(nameof(MinTitleWidth), 120);

        public double MinTitleWidth
        {
            get => GetValue(MinTitleWidthProperty);
            set => SetValue(MinTitleWidthProperty, value);
        }

        public static readonly AttachedProperty<bool> IsTitleProperty =
            AvaloniaProperty.RegisterAttached<TitleCenteredPanel, Control, bool>("IsTitle");

        public static bool GetIsTitle(Control control) => control.GetValue(IsTitleProperty);
        public static void SetIsTitle(Control control, bool value) => control.SetValue(IsTitleProperty, value);

        static TitleCenteredPanel()
        {
            AffectsMeasure<TitleCenteredPanel>(ItemWidthProperty, SpacingProperty, MinTitleWidthProperty);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            CountItems(out var title, out var left, out var right);
            title?.Measure(new Size(double.PositiveInfinity, availableSize.Height));

            var sideCount = Math.Max(left, right);
            var width = availableSize.Width;
            if (double.IsInfinity(width))
                width = (title?.DesiredSize.Width ?? 0) + (sideCount * ItemWidth + Spacing) * 2;

            var maxTitleWidth = Math.Min(width, Math.Max(MinTitleWidth, width - (sideCount * ItemWidth + Spacing) * 2));
            title?.Measure(new Size(maxTitleWidth, availableSize.Height));
            _titleWidth = Math.Min(title?.DesiredSize.Width ?? 0, maxTitleWidth);

            var sideWidth = Math.Max(0, (width - _titleWidth) * 0.5 - Spacing);
            _itemWidth = sideCount > 0 ? Math.Min(ItemWidth, sideWidth / sideCount) : ItemWidth;

            var height = title?.DesiredSize.Height ?? 0;
            foreach (var child in Children)
            {
                if (child == title)
                    continue;

                child.Measure(new Size(_itemWidth, availableSize.Height));
                height = Math.Max(height, child.DesiredSize.Height);
            }

            return new Size(width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            CountItems(out var title, out var left, out _);

            var titleX = (finalSize.Width - _titleWidth) * 0.5;
            var x = titleX - Spacing - left * _itemWidth;
            foreach (var child in Children)
            {
                if (!child.IsVisible)
                    continue;

                if (child == title)
                {
                    child.Arrange(new Rect(titleX, 0, _titleWidth, finalSize.Height));
                    x = titleX + _titleWidth + Spacing;
                }
                else
                {
                    child.Arrange(new Rect(x, 0, _itemWidth, finalSize.Height));
                    x += _itemWidth;
                }
            }

            return finalSize;
        }

        private void CountItems(out Control title, out int left, out int right)
        {
            title = null;
            left = 0;
            right = 0;

            foreach (var child in Children)
            {
                if (GetIsTitle(child))
                    title = child;
                else if (!child.IsVisible)
                    continue;
                else if (title == null)
                    left++;
                else
                    right++;
            }
        }

        private double _titleWidth = 0;
        private double _itemWidth = 0;
    }
}
