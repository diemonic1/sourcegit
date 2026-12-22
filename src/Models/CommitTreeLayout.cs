using System;
using System.Collections.Generic;

using Avalonia;

namespace SourceGit.Models
{
    /// <summary>
    ///     Places commits as a tree that grows from the first commit in the center. The default branch goes straight up,
    ///     the others go to both sides of it, and the more of them there are, the lower they get.
    ///
    ///     Every line of commits is a ray from the center: the distance is the number of commits from the root and the angle
    ///     is the same for the whole line. A line leaves its parent between two neighbour distances only, and lines that
    ///     start closer to the center are placed further from the parent, so lines never cross each other.
    /// </summary>
    public class CommitTreeLayout
    {
        public const double Spacing = 24;

        public record Node(Commit Commit, Point Position, double Angle, int Color, int Line);
        public record Line(List<Point> Points, int Color);
        public record Link(int Source, int Target, Point From, Point Control, Point To, int Color);

        // Nodes have the same order as commits.
        public List<Node> Nodes { get; } = [];
        public List<Line> Lines { get; } = [];
        public List<Link> Links { get; } = [];
        public Rect Bounds { get; private set; } = new();
        public int DefaultTip { get; private set; } = -1;

        public int IndexOf(string sha)
        {
            return _indices.GetValueOrDefault(sha, -1);
        }

        public static CommitTreeLayout Generate(List<Commit> commits, int defaultTip)
        {
            var layout = new CommitTreeLayout();
            if (commits.Count > 0)
                layout.Build(commits, Math.Clamp(defaultTip, 0, commits.Count - 1));
            return layout;
        }

        private void Build(List<Commit> commits, int defaultTip)
        {
            var count = commits.Count;
            DefaultTip = defaultTip;

            for (var i = 0; i < count; i++)
                _indices[commits[i].SHA] = i;

            // Children always go before parents in the list.
            var parents = new int[count];
            for (var i = 0; i < count; i++)
            {
                parents[i] = -1;
                foreach (var sha in commits[i].Parents)
                {
                    if (_indices.TryGetValue(sha, out var parent) && parent > i)
                    {
                        parents[i] = parent;
                        break;
                    }
                }
            }

            var isTrunk = new bool[count];
            for (var i = defaultTip; i >= 0; i = parents[i])
                isTrunk[i] = true;

            // Only one commit is in the center. Other commits without parents start next to it.
            var depths = new int[count];
            for (var i = count - 1; i >= 0; i--)
            {
                if (parents[i] >= 0)
                    depths[i] = depths[parents[i]] + 1;
                else
                    depths[i] = isTrunk[i] ? 0 : 1;
            }

            // The longest way continues the line of its parent.
            var maxDepths = new int[count];
            var next = new int[count];
            Array.Fill(next, -1);
            for (var i = 0; i < count; i++)
            {
                maxDepths[i] = Math.Max(maxDepths[i], depths[i]);

                var parent = parents[i];
                if (parent < 0)
                    continue;

                maxDepths[parent] = Math.Max(maxDepths[parent], maxDepths[i]);

                if (isTrunk[parent])
                {
                    if (isTrunk[i])
                        next[parent] = i;
                }
                else if (next[parent] < 0 || maxDepths[i] > maxDepths[next[parent]])
                {
                    next[parent] = i;
                }
            }

            // Parents go before children here.
            var chains = new List<Chain>();
            var chainOf = new Chain[count];
            Chain trunk = null;
            for (var i = count - 1; i >= 0; i--)
            {
                var parent = parents[i];
                if (parent >= 0 && next[parent] == i)
                {
                    chainOf[i] = chainOf[parent];
                }
                else
                {
                    chainOf[i] = new Chain() { Start = depths[i], Max = maxDepths[i], ForkFrom = parent };
                    chains.Add(chainOf[i]);
                    if (isTrunk[i])
                        trunk = chainOf[i];
                }

                chainOf[i].End = depths[i];
                chainOf[i].Count++;
            }

            foreach (var chain in chains)
            {
                if (chain != trunk)
                {
                    chain.Parent = chain.ForkFrom >= 0 ? chainOf[chain.ForkFrom] : trunk;
                    chain.Parent.Children.Add(chain);
                    trunk.Max = Math.Max(trunk.Max, chain.Max);
                }
            }

            var order = new List<Chain>(chains);
            order.Sort((l, r) => r.Start.CompareTo(l.Start));
            order.Remove(trunk);
            order.Add(trunk);

            foreach (var chain in order)
            {
                foreach (var child in chain.Children)
                    chain.Total += child.Total;
                chain.Total += chain.Count;

                // Lines that start further go closer to the parent.
                chain.Children.Sort((l, r) => l.Start != r.Start ? r.Start.CompareTo(l.Start) : l.Max.CompareTo(r.Max));
            }

            // Branches lean to the sides as much as there is space. If they do not fit at all, move everything from the center.
            _origin = 0;
            var spread = 1.0;
            while (!Pack(order, trunk, spread))
            {
                if (spread > 0.1)
                    spread *= 0.6;
                else
                    _origin = _origin * 1.4 + Spacing * 2;
            }

            var color = 0;
            var index = 0;
            foreach (var chain in chains)
            {
                chain.Index = index++;

                // Color 0 is only for the default branch.
                chain.Color = chain == trunk ? 0 : 1 + color++ % 9;
            }

            // Every chain but the trunk is ordered after its parent when sorted by the start.
            for (var i = order.Count - 2; i >= 0; i--)
                order[i].Angle = order[i].Parent.Angle + order[i].Offset;

            double left = 0, top = 0, right = 0, bottom = 0;
            for (var i = 0; i < count; i++)
            {
                var chain = chainOf[i];
                var pos = ToPoint(depths[i], chain.Angle);
                Nodes.Add(new Node(commits[i], pos, chain.Angle, chain.Color, chain.Index));
                left = Math.Min(left, pos.X);
                right = Math.Max(right, pos.X);
                top = Math.Min(top, pos.Y);
                bottom = Math.Max(bottom, pos.Y);
            }

            Bounds = new Rect(left, top, right - left, bottom - top);

            foreach (var chain in chains)
                Lines.Add(CreateLine(chain));

            for (var i = 0; i < count; i++)
            {
                foreach (var sha in commits[i].Parents)
                {
                    if (_indices.TryGetValue(sha, out var parent) && parent > i && parent != parents[i])
                        Links.Add(CreateLink(parent, i, depths[parent], depths[i]));
                }
            }
        }

        private bool Pack(List<Chain> order, Chain trunk, double spread)
        {
            foreach (var chain in order)
            {
                // Angles occupied to the left and to the right of the chain, for every distance from the center.
                var size = chain.Max - chain.Start + 1;
                var min = new double[size];
                var max = new double[size];
                for (var i = 0; i < size; i++)
                {
                    var isOwn = chain.Start + i <= chain.End;
                    min[i] = isOwn ? 0 : double.PositiveInfinity;
                    max[i] = isOwn ? 0 : double.NegativeInfinity;
                }

                int leftLoad = 0, rightLoad = 0;
                foreach (var child in chain.Children)
                {
                    var shift = child.Start - chain.Start;
                    var toRight = GetGap(child.Start);
                    var toLeft = toRight;
                    for (var i = 0; i < child.MinAngles.Length; i++)
                    {
                        var gap = GetGap(child.Start + i);
                        toRight = Math.Max(toRight, max[shift + i] - child.MinAngles[i] + gap);
                        toLeft = Math.Max(toLeft, child.MaxAngles[i] - min[shift + i] + gap);
                    }

                    var length = (child.Max - child.Start + 1) * Spacing;
                    var limit = chain == trunk ? Math.PI * 2 / 3 : Math.PI / 4;
                    var lean = spread * Math.Min(limit, length * 0.8 / GetRadius(Math.Max(child.Start - 1, 1)));

                    var isRight = Math.Abs(toRight - toLeft) < 0.001 ? rightLoad <= leftLoad : toRight < toLeft;
                    if (isRight)
                        rightLoad += child.Total;
                    else
                        leftLoad += child.Total;

                    child.Offset = isRight ? toRight + lean : -toLeft - lean;
                    for (var i = 0; i < child.MinAngles.Length; i++)
                    {
                        min[shift + i] = Math.Min(min[shift + i], child.MinAngles[i] + child.Offset);
                        max[shift + i] = Math.Max(max[shift + i], child.MaxAngles[i] + child.Offset);
                    }

                    child.MinAngles = null;
                    child.MaxAngles = null;
                }

                chain.MinAngles = min;
                chain.MaxAngles = max;

                // No sense to continue, it takes more than the full circle.
                for (var i = 0; i < size; i++)
                {
                    if (chain.Start + i > 0 && max[i] - min[i] + GetGap(chain.Start + i) > Math.PI * 2)
                        return false;
                }
            }

            return true;
        }

        private Line CreateLine(Chain chain)
        {
            var points = new List<Point>();
            if (chain.ForkFrom >= 0)
            {
                var from = chain.Parent.Angle;
                var delta = chain.Angle - from;
                var steps = chain.Start == 1 ? 1 : (int)Math.Clamp(Math.Abs(delta) * GetRadius(chain.Start) / 8, 6, 96);
                for (var i = 0; i < steps; i++)
                {
                    var t = (double)i / steps;
                    var radius = GetRadius(chain.Start - 1) * (1 - t) + GetRadius(chain.Start) * t;
                    points.Add(ToPoint(radius, from + delta * t * t * (3 - 2 * t)));
                }
            }

            points.Add(ToPoint(chain.Start, chain.Angle));
            if (chain.End > chain.Start)
                points.Add(ToPoint(chain.End, chain.Angle));
            return new Line(points, chain.Color);
        }

        private Link CreateLink(int from, int to, int fromDepth, int toDepth)
        {
            // Goes along the merged branch first and then turns to the merge commit.
            var source = Nodes[from];
            var target = Nodes[to];
            var control = toDepth > fromDepth ?
                ToPoint(toDepth, source.Angle) :
                ToPoint(GetRadius(fromDepth) + Spacing, (source.Angle + target.Angle) * 0.5);
            return new Link(from, to, source.Position, control, target.Position, source.Color);
        }

        private double GetRadius(int depth)
        {
            return depth == 0 ? 0 : _origin + depth * Spacing;
        }

        private double GetGap(int depth)
        {
            return Spacing / GetRadius(Math.Max(depth, 1));
        }

        private Point ToPoint(int depth, double angle)
        {
            return ToPoint(GetRadius(depth), angle);
        }

        private static Point ToPoint(double radius, double angle)
        {
            return new Point(radius * Math.Sin(angle), -radius * Math.Cos(angle));
        }

        /// <summary>
        ///     Commits that go one after another on the same ray.
        /// </summary>
        private class Chain
        {
            public int Start = 0;
            public int End = 0;
            public int Max = 0;
            public int Count = 0;
            public int Total = 0;
            public int Color = 0;
            public int Index = 0;
            public int ForkFrom = -1;
            public Chain Parent = null;
            public List<Chain> Children = [];
            public double Offset = 0;
            public double Angle = 0;
            public double[] MinAngles = null;
            public double[] MaxAngles = null;
        }

        private readonly Dictionary<string, int> _indices = [];
        private double _origin = 0;
    }
}
