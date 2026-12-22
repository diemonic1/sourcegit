using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace SourceGit.Views
{
    public class BookmarkSelector : Control
    {
        public static readonly DirectProperty<BookmarkSelector, int> BookmarkProperty =
            AvaloniaProperty.RegisterDirect<BookmarkSelector, int>(
                nameof(Bookmark),
                static o => o.Bookmark,
                static (o, v) => o.Bookmark = v);

        public int Bookmark
        {
            get => _bookmark;
            set => SetAndRaise(BookmarkProperty, ref _bookmark, value);
        }

        public static readonly DirectProperty<BookmarkSelector, string> EmojiProperty =
            AvaloniaProperty.RegisterDirect<BookmarkSelector, string>(
                nameof(Emoji),
                static o => o.Emoji,
                static (o, v) => o.Emoji = v);

        public string Emoji
        {
            get => _emoji;
            set => SetAndRaise(EmojiProperty, ref _emoji, value);
        }

        public BookmarkSelector()
        {
            var geo = Application.Current!.FindResource("Icons.Bookmark") as StreamGeometry;
            _icon = geo!.Clone();
            var iconBounds = _icon.Bounds;
            var translation = Matrix.CreateTranslation(-(Vector)iconBounds.Position);
            var scale = Math.Min(14.0 / iconBounds.Width, 14.0 / iconBounds.Height);
            var transform = translation * Matrix.CreateScale(scale, scale);
            if (_icon.Transform == null || _icon.Transform.Value == Matrix.Identity)
                _icon.Transform = new MatrixTransform(transform);
            else
                _icon.Transform = new MatrixTransform(_icon.Transform.Value * transform);

            var x = 2.0;
            for (var i = 0; i < Models.Bookmarks.Brushes.Length; i++)
            {
                var hitBox = new Rect(x - 2.5, 2.5, 18, 20);
                _hitBoxes.Add(hitBox);
                x += 26;
            }

            _emojiHitBox = new Rect(x - 2.5, 2.5, 18, 20);
        }

        public override void Render(DrawingContext context)
        {
            // Just enable clicking anywhere in the control.
            context.FillRectangle(Brushes.Transparent, new Rect(0, 0, Bounds.Width, Bounds.Height));

            var defaultBrush = this.FindResource("Brush.FG1") as IBrush;
            var selectedBorder = new Pen(new SolidColorBrush((Color)this.FindResource("SystemAccentColor")!));

            for (var i = 0; i < _hitBoxes.Count; i++)
            {
                var hitBox = _hitBoxes[i];
                if (i == _bookmark && string.IsNullOrEmpty(_emoji))
                    context.DrawRectangle(selectedBorder, hitBox, 3);

                var bursh = Models.Bookmarks.Get(i) ?? defaultBrush;
                using (context.PushTransform(Matrix.CreateTranslation(hitBox.X + 3, 5)))
                    context.DrawGeometry(bursh, null, _icon);
            }

            // The last one is a bookmark with an emoji on it.
            if (string.IsNullOrEmpty(_emoji))
            {
                using (context.PushOpacity(0.45))
                using (context.PushTransform(Matrix.CreateTranslation(_emojiHitBox.X + 3, 5)))
                    context.DrawGeometry(defaultBrush, null, _icon);

                context.DrawEmoji("🙂", _emojiHitBox.Translate(new Vector(0, -1)), 11);
            }
            else
            {
                context.DrawRectangle(selectedBorder, _emojiHitBox, 3);
                context.DrawEmoji(_emoji, _emojiHitBox, 13);
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == BookmarkProperty || change.Property == EmojiProperty)
                InvalidateVisual();
            else if (change.Property.Name == nameof(ActualThemeVariant) && change.NewValue != null)
                InvalidateVisual();
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                var pos = e.GetPosition(this);
                if (_emojiHitBox.Contains(pos))
                    OpenEmojiPicker();

                for (var i = 0; i < _hitBoxes.Count; i++)
                {
                    if (_hitBoxes[i].Contains(pos))
                    {
                        Bookmark = i;
                        Emoji = string.Empty;
                        break;
                    }
                }

                e.Handled = true;
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(9 * 14 + 8 * 12 + 4, 24);
        }

        private void OpenEmojiPicker()
        {
            var picker = new EmojiPicker();
            var flyout = new Flyout() { Content = picker, Placement = PlacementMode.Bottom };
            picker.EmojiSelected += (_, emoji) =>
            {
                Emoji = emoji;
                flyout.Hide();
            };
            flyout.ShowAt(this);
        }

        private int _bookmark = 0;
        private string _emoji = string.Empty;
        private Rect _emojiHitBox;
        private Geometry _icon = null;
        private List<Rect> _hitBoxes = [];
    }
}
