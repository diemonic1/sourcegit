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

        // Adds the folder icon as the first (default) item.
        public static readonly StyledProperty<bool> IsForGroupProperty =
            AvaloniaProperty.Register<BookmarkSelector, bool>(nameof(IsForGroup));

        public bool IsForGroup
        {
            get => GetValue(IsForGroupProperty);
            set => SetValue(IsForGroupProperty, value);
        }

        // Nothing is highlighted when a custom icon is used instead of bookmarks.
        public static readonly StyledProperty<bool> IsInactiveProperty =
            AvaloniaProperty.Register<BookmarkSelector, bool>(nameof(IsInactive));

        public bool IsInactive
        {
            get => GetValue(IsInactiveProperty);
            set => SetValue(IsInactiveProperty, value);
        }

        // Unlike properties, it is raised even if the same item is selected again.
        public event EventHandler ItemSelected;

        public BookmarkSelector()
        {
            _icon = LoadIcon("Icons.Bookmark");
            _folderIcon = LoadIcon("Icons.Folder");
            UpdateItems();
        }

        private static Geometry LoadIcon(string key)
        {
            var geo = Application.Current!.FindResource(key) as StreamGeometry;
            var icon = geo!.Clone();
            var iconBounds = icon.Bounds;
            var translation = Matrix.CreateTranslation(-(Vector)iconBounds.Position);
            var scale = Math.Min(14.0 / iconBounds.Width, 14.0 / iconBounds.Height);
            var transform = translation * Matrix.CreateScale(scale, scale);
            if (icon.Transform == null || icon.Transform.Value == Matrix.Identity)
                icon.Transform = new MatrixTransform(transform);
            else
                icon.Transform = new MatrixTransform(icon.Transform.Value * transform);
            return icon;
        }

        private void UpdateItems()
        {
            _values.Clear();
            _hitBoxes.Clear();

            for (var i = 0; i < Models.Bookmarks.Brushes.Length; i++)
                _values.Add(i);
            if (IsForGroup)
                _values.Insert(1, Models.Bookmarks.GroupDefault);

            var x = 2.0;
            for (var i = 0; i < _values.Count; i++)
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
                if (!IsInactive && _values[i] == _bookmark && string.IsNullOrEmpty(_emoji))
                    context.DrawRectangle(selectedBorder, hitBox, 3);

                var isFolder = IsForGroup && _values[i] == 0;
                var icon = isFolder ? _folderIcon : _icon;
                var iconSize = icon.Bounds.Size;
                var bursh = Models.Bookmarks.Get(_values[i]) ?? defaultBrush;
                var offset = isFolder ?
                    new Point(hitBox.Center.X - iconSize.Width * 0.5, hitBox.Center.Y - iconSize.Height * 0.5) :
                    new Point(hitBox.X + 3, 5);
                using (context.PushTransform(Matrix.CreateTranslation(offset.X, offset.Y)))
                    context.DrawGeometry(bursh, null, icon);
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
                if (!IsInactive)
                    context.DrawRectangle(selectedBorder, _emojiHitBox, 3);
                context.DrawEmoji(_emoji, _emojiHitBox, 13);
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == BookmarkProperty || change.Property == EmojiProperty || change.Property == IsInactiveProperty)
                InvalidateVisual();
            else if (change.Property == IsForGroupProperty)
            {
                UpdateItems();
                InvalidateMeasure();
                InvalidateVisual();
            }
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
                        Bookmark = _values[i];
                        Emoji = string.Empty;
                        ItemSelected?.Invoke(this, EventArgs.Empty);
                        break;
                    }
                }

                e.Handled = true;
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(_emojiHitBox.Right + 1.5, 24);
        }

        private void OpenEmojiPicker()
        {
            var picker = new EmojiPicker();
            var flyout = new Flyout() { Content = picker, Placement = PlacementMode.Bottom };
            picker.EmojiSelected += (_, emoji) =>
            {
                Emoji = emoji;
                ItemSelected?.Invoke(this, EventArgs.Empty);
                flyout.Hide();
            };
            flyout.ShowAt(this);
        }

        private int _bookmark = 0;
        private string _emoji = string.Empty;
        private Rect _emojiHitBox;
        private Geometry _icon = null;
        private Geometry _folderIcon = null;
        private List<int> _values = [];
        private List<Rect> _hitBoxes = [];
    }
}
