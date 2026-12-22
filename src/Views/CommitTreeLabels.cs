using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Media;

namespace SourceGit.Views
{
    /// <summary>
    ///     Selects labels of `CommitTreeCanvas` that do not cover each other. The result depends on the zoom only, so labels
    ///     do not change while the canvas moves.
    /// </summary>
    public class CommitTreeLabels
    {
        public const int MAX_TEXT_LENGTH = 48;
        public const double REFS_FONT_SIZE = 11;
        public const double SUBJECT_FONT_SIZE = 12;

        /// <summary>
        ///     `Transform` turns the label around its commit, `Box` is its place relative to the center of the tree.
        /// </summary>
        public record Label(int Index, Rect Rect, Matrix Transform, Rect Box, bool IsSubjectVisible);

        public CommitTreeLabels(Models.CommitTreeLayout layout, bool[] mutedLines, FontFamily font)
        {
            _layout = layout;
            _mutedLines = mutedLines;

            var regular = GetGlyphs(font, FontWeight.Normal);
            var bold = GetGlyphs(font, FontWeight.Bold);
            var count = layout.Nodes.Count;
            _refsWidths = new double[count];
            _subjectWidths = new double[count];
            for (var i = 0; i < count; i++)
            {
                var commit = layout.Nodes[i].Commit;
                if (commit.HasDecorators)
                    _refsWidths[i] = Measure(GetRefs(commit), bold, REFS_FONT_SIZE) + 12;
                _subjectWidths[i] = Measure(Trim(commit.Subject), regular, SUBJECT_FONT_SIZE);
            }
        }

        public static double GetSubjectOpacity(double zoom)
        {
            // Names of commits appear when there is enough space between them.
            return Math.Clamp((Models.CommitTreeLayout.Spacing * zoom - 12) / 8, 0, 1);
        }

        public static string GetRefs(Models.Commit commit)
        {
            var names = new List<string>();
            for (var i = 0; i < commit.Decorators.Count && i < 3; i++)
                names.Add(commit.Decorators[i].Name);

            var refs = Trim(string.Join(", ", names));
            return commit.Decorators.Count > 3 ? $"{refs} +{commit.Decorators.Count - 3}" : refs;
        }

        public static string Trim(string text)
        {
            return text.Length > MAX_TEXT_LENGTH ? string.Concat(text.AsSpan(0, MAX_TEXT_LENGTH).TrimEnd(), "…") : text;
        }

        public Label Create(int index, double zoom, bool isSubjectVisible)
        {
            var node = _layout.Nodes[index];
            var refsWidth = _refsWidths[index];
            var width = refsWidth;
            if (isSubjectVisible && _subjectWidths[index] > 0)
                width += _subjectWidths[index] + (refsWidth > 0 ? 6 : 0);

            // Labels along horizontal lines are tilted, otherwise each of them would cover the next commits.
            var direction = Math.Cos(node.Angle);
            var tilt = Math.Abs(direction) > 0.5 ? 0 : (node.Angle < 0 == direction > 0 ? -TILT : TILT);
            var toLeft = tilt == 0 && Math.Sin(node.Angle) < -0.01;
            var start = CommitTreeCanvas.GetNodeRadius(zoom) * 1.5 + 8;
            var height = refsWidth > 0 ? 18 : 14;
            var rect = new Rect(toLeft ? -start - width : start, -height * 0.5, width, height);
            var transform = Matrix.CreateRotation(tilt);
            var position = node.Position * zoom;
            return new Label(index, rect, transform, rect.TransformToAABB(transform).Translate(position), isSubjectVisible);
        }

        public List<Label> Select(double zoom)
        {
            var isSubjectVisible = GetSubjectOpacity(zoom) > 0;
            var tips = new List<int>();
            var heads = new List<int>();
            var others = new List<int>();
            for (var i = 0; i < _layout.Nodes.Count; i++)
            {
                var node = _layout.Nodes[i];
                if (_mutedLines != null && _mutedLines[node.Line])
                    continue;

                if (i == _layout.DefaultTip || node.Commit.IsCurrentHead)
                    tips.Add(i);
                else if (node.Commit.Decorators.Exists(x => x.Type is Models.DecoratorType.LocalBranchHead or Models.DecoratorType.RemoteBranchHead))
                    heads.Add(i);
                else if (isSubjectVisible)
                    others.Add(i);
            }

            var labels = new List<Label>();
            var cells = new Dictionary<(int, int), List<Label>>();
            foreach (var group in new[] { tips, heads, others })
            {
                foreach (var i in group)
                {
                    var label = Create(i, zoom, isSubjectVisible);
                    if (label.Rect.Width > 0 && TryPlace(cells, label))
                        labels.Add(label);
                }
            }

            return labels;
        }

        private static bool TryPlace(Dictionary<(int, int), List<Label>> cells, Label label)
        {
            var left = (int)Math.Floor(label.Box.X / CELL);
            var right = (int)Math.Floor(label.Box.Right / CELL);
            var top = (int)Math.Floor(label.Box.Y / CELL);
            var bottom = (int)Math.Floor(label.Box.Bottom / CELL);

            for (var x = left; x <= right; x++)
            {
                for (var y = top; y <= bottom; y++)
                {
                    if (cells.TryGetValue((x, y), out var placed) && placed.Exists(other => IsCrossing(label, other)))
                        return false;
                }
            }

            for (var x = left; x <= right; x++)
            {
                for (var y = top; y <= bottom; y++)
                {
                    if (!cells.TryGetValue((x, y), out var placed))
                        cells[(x, y)] = placed = [];
                    placed.Add(label);
                }
            }

            return true;
        }

        private static bool IsCrossing(Label a, Label b)
        {
            if (!a.Box.Intersects(b.Box))
                return false;

            return a.Transform == b.Transform && a.Transform.IsIdentity || !(IsSeparated(a, b) || IsSeparated(b, a));
        }

        // Compares projections to both sides of the first label.
        private static bool IsSeparated(Label a, Label b)
        {
            var axisX = new Vector(a.Transform.M11, a.Transform.M12);
            var axisY = new Vector(a.Transform.M21, a.Transform.M22);
            var otherX = new Vector(b.Transform.M11, b.Transform.M12) * (b.Rect.Width * 0.5);
            var otherY = new Vector(b.Transform.M21, b.Transform.M22) * (b.Rect.Height * 0.5);
            var delta = b.Box.Center - a.Box.Center;

            return IsFar(axisX, a.Rect.Width * 0.5) || IsFar(axisY, a.Rect.Height * 0.5);

            bool IsFar(Vector axis, double half)
            {
                var other = Math.Abs(Vector.Dot(otherX, axis)) + Math.Abs(Vector.Dot(otherY, axis));
                return Math.Abs(Vector.Dot(delta, axis)) >= half + other;
            }
        }

        private static IGlyphTypeface GetGlyphs(FontFamily font, FontWeight weight)
        {
            return FontManager.Current.TryGetGlyphTypeface(new Typeface(font, FontStyle.Normal, weight), out var glyphs) ? glyphs : null;
        }

        // Creating real texts for all commits would take seconds.
        private static double Measure(string text, IGlyphTypeface glyphs, double size)
        {
            if (glyphs == null)
                return text.Length * size * 0.6;

            var width = 0.0;
            var scale = size / glyphs.Metrics.DesignEmHeight;
            foreach (var c in text)
                width += glyphs.TryGetGlyph(c, out var glyph) ? glyphs.GetGlyphAdvance(glyph) * scale : size;
            return width;
        }

        private const double TILT = Math.PI / 4;
        private const double CELL = 96;

        private readonly Models.CommitTreeLayout _layout;
        private readonly bool[] _mutedLines;
        private readonly double[] _refsWidths;
        private readonly double[] _subjectWidths;
    }
}
