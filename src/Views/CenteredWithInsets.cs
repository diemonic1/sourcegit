using System;

using Avalonia;
using Avalonia.Controls;

namespace SourceGit.Views
{
    /// <summary>
    ///     Centers its child in the full width. `Padding` is a reserved area that the child never covers: a long child is
    ///     moved off the center first and then shrunk.
    /// </summary>
    public class CenteredWithInsets : Decorator
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            if (Child == null)
                return new Size();

            Child.Measure(availableSize.Deflate(Padding));

            var width = Child.DesiredSize.Width + Math.Max(Padding.Left, Padding.Right) * 2;
            var height = Child.DesiredSize.Height + Padding.Top + Padding.Bottom;
            return new Size(Math.Min(width, availableSize.Width), Math.Min(height, availableSize.Height));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (Child == null)
                return finalSize;

            var area = new Rect(finalSize).Deflate(Padding);
            var width = Math.Min(Child.DesiredSize.Width, area.Width);
            var x = Math.Max(area.Left, Math.Min((finalSize.Width - width) * 0.5, area.Right - width));
            Child.Arrange(new Rect(x, area.Y, width, area.Height));
            return finalSize;
        }
    }
}
