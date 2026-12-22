using System;

using Avalonia;
using Avalonia.Controls;

namespace SourceGit.Views
{
    /// <summary>
    ///     Horizontal list of tabs. With `UseEqualWidth` every tab is as wide as the widest one.
    /// </summary>
    public class LauncherTabsPanel : StackPanel
    {
        public static readonly StyledProperty<bool> UseEqualWidthProperty =
            AvaloniaProperty.Register<LauncherTabsPanel, bool>(nameof(UseEqualWidth));

        public bool UseEqualWidth
        {
            get => GetValue(UseEqualWidthProperty);
            set => SetValue(UseEqualWidthProperty, value);
        }

        static LauncherTabsPanel()
        {
            AffectsMeasure<LauncherTabsPanel>(UseEqualWidthProperty);
            AffectsArrange<LauncherTabsPanel>(UseEqualWidthProperty);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (!UseEqualWidth)
                return base.MeasureOverride(availableSize);

            _tabWidth = 0;
            var height = 0.0;
            foreach (var child in Children)
            {
                child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
                _tabWidth = Math.Max(_tabWidth, child.DesiredSize.Width);
                height = Math.Max(height, child.DesiredSize.Height);
            }

            return new Size(_tabWidth * Children.Count, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (!UseEqualWidth)
                return base.ArrangeOverride(finalSize);

            for (var i = 0; i < Children.Count; i++)
                Children[i].Arrange(new Rect(i * _tabWidth, 0, _tabWidth, finalSize.Height));

            return finalSize;
        }

        private double _tabWidth = 0;
    }
}
