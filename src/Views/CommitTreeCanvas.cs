using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace SourceGit.Views
{
    /// <summary>
    ///     Draws `ViewModels.CommitTree`. Any mouse button drags the canvas, the wheel zooms it. On a touchpad two fingers
    ///     move the canvas and a pinch zooms it.
    /// </summary>
    public class CommitTreeCanvas : Control
    {
        public static readonly StyledProperty<ViewModels.CommitTree> TreeProperty =
            AvaloniaProperty.Register<CommitTreeCanvas, ViewModels.CommitTree>(nameof(Tree));

        public ViewModels.CommitTree Tree
        {
            get => GetValue(TreeProperty);
            set => SetValue(TreeProperty, value);
        }

        public static readonly StyledProperty<List<Models.Commit>> SelectedCommitsProperty =
            AvaloniaProperty.Register<CommitTreeCanvas, List<Models.Commit>>(nameof(SelectedCommits), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

        public List<Models.Commit> SelectedCommits
        {
            get => GetValue(SelectedCommitsProperty);
            set => SetValue(SelectedCommitsProperty, value);
        }

        public static readonly StyledProperty<IBrush> BackgroundProperty =
            AvaloniaProperty.Register<CommitTreeCanvas, IBrush>(nameof(Background), Brushes.Transparent);

        public IBrush Background
        {
            get => GetValue(BackgroundProperty);
            set => SetValue(BackgroundProperty, value);
        }

        public static readonly StyledProperty<IBrush> ForegroundProperty =
            AvaloniaProperty.Register<CommitTreeCanvas, IBrush>(nameof(Foreground), Brushes.White);

        public IBrush Foreground
        {
            get => GetValue(ForegroundProperty);
            set => SetValue(ForegroundProperty, value);
        }

        public static readonly StyledProperty<FontFamily> FontFamilyProperty =
            TextBlock.FontFamilyProperty.AddOwner<CommitTreeCanvas>();

        public FontFamily FontFamily
        {
            get => GetValue(FontFamilyProperty);
            set => SetValue(FontFamilyProperty, value);
        }

        // The hovered commit and the position of the mouse.
        public event Action<Models.Commit, Point> HoveredChanged;
        public event Action<Models.Commit> ContextMenuRequested;

        static CommitTreeCanvas()
        {
            AffectsRender<CommitTreeCanvas>(BackgroundProperty);
        }

        public CommitTreeCanvas()
        {
            ClipToBounds = true;
            Gestures.AddPointerTouchPadGestureMagnifyHandler(this, OnTouchPadMagnify);
        }

        public static double GetNodeRadius(double zoom)
        {
            return Math.Clamp(Models.CommitTreeLayout.Spacing * zoom * 0.2, 1.5, 7);
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Background, new Rect(Bounds.Size));

            if (Tree is not { Layout: { Nodes.Count: > 0 } layout } tree)
                return;

            if (_geometries.Count == 0)
                CreateGeometries(layout);

            var zoom = tree.Zoom;
            var spacing = Models.CommitTreeLayout.Spacing * zoom;
            var thickness = Math.Clamp(spacing * 0.12, 1, 3);

            using (context.PushTransform(new Matrix(zoom, 0, 0, zoom, tree.Offset.X, tree.Offset.Y)))
            {
                using (context.PushOpacity(0.35))
                {
                    foreach (var (color, geometry) in _links)
                        context.DrawGeometry(null, new Pen(GetBrush(color), Math.Max(1, thickness * 0.6) / zoom), geometry);
                }

                // Gray lines are below others.
                if (_geometries.TryGetValue(MUTED, out var mutedLines))
                    context.DrawGeometry(null, new Pen(GetBrush(MUTED), thickness / zoom, lineJoin: PenLineJoin.Round), mutedLines);

                foreach (var (color, geometry) in _geometries)
                {
                    if (color == MUTED)
                        continue;

                    context.DrawGeometry(null, new Pen(GetBrush(color), (color == 0 ? thickness * 1.4 : thickness) / zoom, lineJoin: PenLineJoin.Round), geometry);
                }
            }

            DrawLongLinks(context, tree, layout, thickness);

            // Only what is visible.
            var area = new Rect(Bounds.Size).Inflate(8);
            var visible = new List<int>();
            for (var i = 0; i < layout.Nodes.Count; i++)
            {
                if (area.Contains(tree.ToScreen(layout.Nodes[i].Position)))
                    visible.Add(i);
            }

            var selected = new HashSet<int>();
            foreach (var c in SelectedCommits ?? [])
                selected.Add(layout.IndexOf(c.SHA));

            var radius = GetNodeRadius(zoom);
            foreach (var i in visible)
            {
                var node = layout.Nodes[i];
                var isMarked = selected.Contains(i) || i == _hovered;
                var color = GetColor(node.Line, node.Color);
                var isImportant = color != MUTED && (node.Commit.HasDecorators || node.Commit.Parents.Count == 0);
                if (spacing < 5 && !isMarked && !isImportant)
                    continue;

                var center = tree.ToScreen(node.Position);
                var brush = GetBrush(color);
                var size = isImportant ? Math.Max(radius * 1.25, 2.5) : radius;
                if (isMarked)
                    size = Math.Max(size * 1.2, 4);

                if (node.Commit.Parents.Count > 1)
                    context.DrawEllipse(Background, new Pen(brush, Math.Max(1, size * 0.45)), center, size * 0.85, size * 0.85);
                else
                    context.DrawEllipse(brush, null, center, size, size);

                if (selected.Contains(i))
                    context.DrawEllipse(null, new Pen(Foreground, 2), center, size + 4, size + 4);
                else if (node.Commit.IsCurrentHead)
                    context.DrawEllipse(null, new Pen(Foreground), center, size + 3, size + 3);
            }

            DrawLabels(context, tree, layout, selected);
        }

        // Links between far branches would cover the whole tree, so they are shown only for selected and hovered commits.
        private void DrawLongLinks(DrawingContext context, ViewModels.CommitTree tree, Models.CommitTreeLayout layout, double thickness)
        {
            var marked = new HashSet<int>() { _hovered };
            foreach (var c in SelectedCommits ?? [])
                marked.Add(layout.IndexOf(c.SHA));

            foreach (var link in layout.Links)
            {
                if (!marked.Contains(link.Source) && !marked.Contains(link.Target))
                    continue;

                var geometry = new StreamGeometry();
                using (var ctx = geometry.Open())
                {
                    ctx.BeginFigure(tree.ToScreen(link.From), false);
                    ctx.QuadraticBezierTo(tree.ToScreen(link.Control), tree.ToScreen(link.To));
                    ctx.EndFigure(false);
                }

                context.DrawGeometry(null, new Pen(GetBrush(GetColor(layout.Nodes[link.Source].Line, link.Color)), thickness), geometry);
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == TreeProperty)
            {
                if (change.OldValue is ViewModels.CommitTree old)
                    old.PropertyChanged -= OnTreePropertyChanged;

                if (change.NewValue is ViewModels.CommitTree tree)
                {
                    tree.PropertyChanged += OnTreePropertyChanged;
                    tree.SetViewSize(Bounds.Size);
                }

                Reset();
            }
            else if (change.Property == SelectedCommitsProperty)
            {
                if (SelectedCommits is { Count: 1 } commits && IsEffectivelyVisible && !_isSelecting)
                    Tree?.BringIntoView(commits[0].SHA);

                InvalidateVisual();
            }
            else if (change.Property == ForegroundProperty || change.Property == FontFamilyProperty)
            {
                Reset();
            }
            else if (change.Property == BoundsProperty)
            {
                Tree?.SetViewSize(Bounds.Size);
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            _pressed = e.GetPosition(this);
            _last = _pressed.Value;
            _isPanning = false;
            e.Pointer.Capture(this);
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            var pos = e.GetPosition(this);
            if (_pressed is not { } start)
            {
                SetHovered(HitTest(pos), pos);
                return;
            }

            if (!_isPanning && Point.Distance(start, pos) < 4)
                return;

            if (!_isPanning)
            {
                _isPanning = true;
                Cursor = _panCursor;
                SetHovered(-1);
            }

            Tree?.Pan(pos - _last);
            _last = pos;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            var isClick = _pressed != null && !_isPanning;
            StopPanning();
            e.Pointer.Capture(null);
            e.Handled = true;

            var hit = HitTest(e.GetPosition(this));
            if (!isClick || hit < 0)
                return;

            if (e.InitialPressMouseButton is not (MouseButton.Left or MouseButton.Right))
                return;

            // The clicked commit is already visible, do not move the canvas.
            var commit = Tree.Layout.Nodes[hit].Commit;
            _isSelecting = true;
            SetCurrentValue(SelectedCommitsProperty, [commit]);
            _isSelecting = false;

            if (e.InitialPressMouseButton == MouseButton.Right)
                ContextMenuRequested?.Invoke(commit);
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            StopPanning();
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            SetHovered(-1);
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            e.Handled = true;

            if (Tree is not { } tree)
                return;

            var pos = e.GetPosition(this);
            var isWholeStep = e.Delta.X == 0 && e.Delta.Y == Math.Round(e.Delta.Y);

            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                // Windows sends a pinch on a touchpad as the wheel with pressed Ctrl.
                tree.ZoomAt(pos, Math.Pow(isWholeStep ? WHEEL_ZOOM : PINCH_ZOOM, e.Delta.Y));
            }
            else
            {
                // A mouse always scrolls by whole steps and only vertically. A touchpad sends a stream of small parts, some of
                // them may be whole by accident.
                if (!isWholeStep)
                    _lastTouchPadScroll = e.Timestamp;

                if (!isWholeStep || (_lastTouchPadScroll > 0 && e.Timestamp - _lastTouchPadScroll < 400))
                {
                    _lastTouchPadScroll = e.Timestamp;
                    tree.Pan(e.Delta * TOUCHPAD_STEP);
                }
                else
                {
                    tree.ZoomAt(pos, Math.Pow(WHEEL_ZOOM, e.Delta.Y));
                }
            }

            if (_pressed == null)
                SetHovered(HitTest(pos), pos);
        }

        private void OnTouchPadMagnify(object sender, PointerDeltaEventArgs e)
        {
            // Only macOS sends this event.
            Tree?.ZoomAt(e.GetPosition(this), Math.Max(0.2, 1 + e.Delta.X));
            e.Handled = true;
        }

        private void OnTreePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(ViewModels.CommitTree.Layout) or nameof(ViewModels.CommitTree.MutedLines))
                Reset();
            else if (e.PropertyName == nameof(ViewModels.CommitTree.Zoom))
                InvalidateVisual();
        }

        private void Reset()
        {
            _geometries.Clear();
            _links.Clear();
            _texts.Clear();
            _labelSelector = null;
            _selectedLabels = null;
            SetHovered(-1);
            InvalidateVisual();
        }

        private void StopPanning()
        {
            _pressed = null;
            _isPanning = false;
            Cursor = _hovered >= 0 ? _hoverCursor : null;
        }

        private void SetHovered(int index, Point pos = default)
        {
            if (_hovered == index)
                return;

            _hovered = index;
            if (_pressed == null)
                Cursor = index >= 0 ? _hoverCursor : null;

            if (index >= 0 && Tree is { Layout: { } layout })
                HoveredChanged?.Invoke(layout.Nodes[index].Commit, pos);
            else
                HoveredChanged?.Invoke(null, default);

            InvalidateVisual();
        }

        private int HitTest(Point pos)
        {
            if (Tree is not { Layout: { } layout } tree)
                return -1;

            var found = -1;
            var best = Math.Clamp(Models.CommitTreeLayout.Spacing * tree.Zoom * 0.5, 6, 14);
            for (var i = 0; i < layout.Nodes.Count; i++)
            {
                var distance = Point.Distance(pos, tree.ToScreen(layout.Nodes[i].Position));
                if (distance < best)
                {
                    best = distance;
                    found = i;
                }
            }

            if (found >= 0)
                return found;

            foreach (var (index, rect, transform) in _labels)
            {
                if (index < layout.Nodes.Count && transform.TryInvert(out var inverted) && rect.Contains(pos * inverted))
                    return index;
            }

            return -1;
        }

        private void CreateGeometries(Models.CommitTreeLayout layout)
        {
            var contexts = new Dictionary<int, StreamGeometryContext>();
            foreach (var link in layout.Links)
            {
                if (Point.Distance(link.From, link.To) > MAX_LINK_LENGTH)
                    continue;

                var ctx = Open(_links, GetColor(layout.Nodes[link.Source].Line, link.Color));
                ctx.BeginFigure(link.From, false);
                ctx.QuadraticBezierTo(link.Control, link.To);
                ctx.EndFigure(false);
            }

            Close();

            for (var index = 0; index < layout.Lines.Count; index++)
            {
                var line = layout.Lines[index];
                if (line.Points.Count < 2)
                    continue;

                var ctx = Open(_geometries, GetColor(index, line.Color));
                ctx.BeginFigure(line.Points[0], false);
                for (var i = 1; i < line.Points.Count; i++)
                    ctx.LineTo(line.Points[i]);
                ctx.EndFigure(false);
            }

            Close();

            StreamGeometryContext Open(Dictionary<int, StreamGeometry> target, int color)
            {
                if (!contexts.TryGetValue(color, out var ctx))
                {
                    var geometry = new StreamGeometry();
                    target[color] = geometry;
                    ctx = geometry.Open();
                    contexts[color] = ctx;
                }

                return ctx;
            }

            void Close()
            {
                foreach (var (_, ctx) in contexts)
                    ctx.Dispose();
                contexts.Clear();
            }
        }

        private void DrawLabels(DrawingContext context, ViewModels.CommitTree tree, Models.CommitTreeLayout layout, HashSet<int> selected)
        {
            _labels.Clear();
            if (_texts.Count > MAX_TEXTS)
                _texts.Clear();

            var zoom = tree.Zoom;
            _labelSelector ??= new CommitTreeLabels(layout, tree.MutedLines, FontFamily);
            if (_selectedLabels == null || _selectedLabelsZoom != zoom)
            {
                _selectedLabels = _labelSelector.Select(zoom);
                _selectedLabelsZoom = zoom;
            }

            var area = new Rect(Bounds.Size);
            var opacity = CommitTreeLabels.GetSubjectOpacity(zoom);
            foreach (var label in _selectedLabels)
            {
                if (label.Index != _hovered && !selected.Contains(label.Index) && area.Intersects(label.Box.Translate(tree.Offset)))
                    DrawLabel(context, tree, layout, label, opacity, false);
            }

            // These are always visible and are drawn over others.
            foreach (var i in selected)
            {
                if (i >= 0 && i != _hovered)
                    DrawLabel(context, tree, layout, _labelSelector.Create(i, zoom, true), 1, true);
            }

            if (_hovered >= 0)
                DrawLabel(context, tree, layout, _labelSelector.Create(_hovered, zoom, true), 1, true);
        }

        private void DrawLabel(DrawingContext context, ViewModels.CommitTree tree, Models.CommitTreeLayout layout, CommitTreeLabels.Label label, double subjectOpacity, bool hasBackground)
        {
            var node = layout.Nodes[label.Index];
            var center = tree.ToScreen(node.Position);
            var transform = label.Transform * Matrix.CreateTranslation(center.X, center.Y);
            var rect = label.Rect;
            _labels.Add((label.Index, rect, transform));

            if (!_texts.TryGetValue(label.Index, out var texts))
            {
                texts = CreateTexts(node.Commit);
                _texts[label.Index] = texts;
            }

            using (context.PushTransform(transform))
            {
                if (hasBackground)
                    context.FillRectangle(Background, rect.Inflate(new Thickness(3, 1)), 4);

                var x = rect.X;
                if (texts.Refs != null)
                {
                    var width = texts.Refs.Width + 12;
                    var brush = GetBrush(GetColor(node.Line, node.Color));
                    var box = new RoundedRect(new Rect(x, -8.5, width, 17), 4);
                    context.DrawRectangle(Background, null, box);
                    using (context.PushOpacity(0.25))
                        context.DrawRectangle(brush, null, box);
                    context.DrawRectangle(null, new Pen(brush), box);
                    context.DrawText(texts.Refs, new Point(x + 6, -texts.Refs.Height * 0.5));
                    x += width + 6;
                }

                if (label.IsSubjectVisible && texts.Subject != null)
                {
                    using (context.PushOpacity(subjectOpacity))
                        context.DrawText(texts.Subject, new Point(x, -texts.Subject.Height * 0.5));
                }
            }
        }

        private Texts CreateTexts(Models.Commit commit)
        {
            return new Texts(
                commit.HasDecorators ? CreateText(CommitTreeLabels.GetRefs(commit), CommitTreeLabels.REFS_FONT_SIZE, FontWeight.Bold) : null,
                commit.Subject.Length > 0 ? CreateText(CommitTreeLabels.Trim(commit.Subject), CommitTreeLabels.SUBJECT_FONT_SIZE, FontWeight.Normal) : null);
        }

        private FormattedText CreateText(string text, double size, FontWeight weight)
        {
            return new FormattedText(
                text,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyle.Normal, weight),
                size,
                Foreground);
        }

        private int GetColor(int line, int color)
        {
            return Tree?.MutedLines is { } muted && muted[line] ? MUTED : color;
        }

        private static IBrush GetBrush(int color)
        {
            return color == MUTED ? _mutedBrush : Models.CommitGraph.GetPen(color).Brush;
        }

        private record Texts(FormattedText Refs, FormattedText Subject);

        private const double WHEEL_ZOOM = 1.25;
        private const double PINCH_ZOOM = 2.5;
        private const double TOUCHPAD_STEP = 60;
        private const int MUTED = -1;
        private const double MAX_LINK_LENGTH = Models.CommitTreeLayout.Spacing * 60;
        private const int MAX_TEXTS = 4000;

        private static readonly IBrush _mutedBrush = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Colors.Gray, 0.4);
        private static readonly Cursor _panCursor = new(StandardCursorType.SizeAll);
        private static readonly Cursor _hoverCursor = new(StandardCursorType.Hand);

        private readonly Dictionary<int, StreamGeometry> _geometries = [];
        private readonly Dictionary<int, StreamGeometry> _links = [];
        private readonly Dictionary<int, Texts> _texts = [];
        private readonly List<(int Index, Rect Rect, Matrix Transform)> _labels = [];
        private CommitTreeLabels _labelSelector = null;
        private List<CommitTreeLabels.Label> _selectedLabels = null;
        private double _selectedLabelsZoom = 0;
        private int _hovered = -1;
        private Point? _pressed = null;
        private Point _last = new();
        private bool _isPanning = false;
        private bool _isSelecting = false;
        private ulong _lastTouchPadScroll = 0;
    }
}
