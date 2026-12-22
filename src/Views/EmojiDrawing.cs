using System.Globalization;

using Avalonia;
using Avalonia.Media;

namespace SourceGit.Views
{
    public static class EmojiDrawing
    {
        public static void DrawEmoji(this DrawingContext context, string emoji, Rect rect, double size)
        {
            var text = new FormattedText(
                emoji,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(Models.Emoji.Font),
                size,
                Brushes.White);

            context.DrawText(text, new Point(rect.Center.X - text.Width * 0.5, rect.Center.Y - text.Height * 0.5));
        }
    }
}
