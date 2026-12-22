using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Commits of the repository as a tree on a canvas, together with the visible part of the canvas.
    /// </summary>
    public class CommitTree : ObservableObject
    {
        public const double MaxZoom = 4;

        public Models.CommitTreeLayout Layout
        {
            get => _layout;
            private set => SetProperty(ref _layout, value);
        }

        /// <summary>
        ///     Lines without own commits. Null when all of them have colors.
        /// </summary>
        public bool[] MutedLines
        {
            get => _mutedLines;
            private set => SetProperty(ref _mutedLines, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public double Zoom
        {
            get => _zoom;
        }

        // Position of the first commit on the screen.
        public Point Offset
        {
            get => _offset;
        }

        // Logarithmic, from 0 to 100, for the slider.
        public double ZoomLevel
        {
            get => 100 * Math.Log(_zoom / GetMinZoom()) / Math.Log(MaxZoom / GetMinZoom());
            set
            {
                if (Math.Abs(value - ZoomLevel) > 0.01)
                {
                    var min = GetMinZoom();
                    var zoom = min * Math.Pow(MaxZoom / min, Math.Clamp(value, 0, 100) / 100);
                    ZoomAt(new Point(_viewSize.Width * 0.5, _viewSize.Height * 0.5), zoom / _zoom);
                }
            }
        }

        public CommitTree(Repository repo)
        {
            _repo = repo;
        }

        public async Task UpdateAsync(List<Models.Commit> commits)
        {
            if (_source == commits)
                return;

            _source = commits;
            IsLoading = _layout == null;

            var layout = await Task.Run(() => Models.CommitTreeLayout.Generate(commits, FindDefaultTip(commits)));
            if (_source != commits)
                return;

            IsLoading = false;
            _mutedLines = null;
            Layout = layout;
            UpdateMutedLines();

            if (_isFitted)
                Fit();
            else
                SetViewport(_zoom, _offset);
        }

        public void SetOwnCommits(Models.OwnCommits ownCommits)
        {
            _ownCommits = ownCommits;
            UpdateMutedLines();
        }

        public void SetViewSize(Size size)
        {
            if (_viewSize == size || size.Width < 1 || size.Height < 1)
                return;

            // Keep the same place in the center.
            var delta = new Point((size.Width - _viewSize.Width) * 0.5, (size.Height - _viewSize.Height) * 0.5);
            _viewSize = size;

            if (_isFitted)
                Fit();
            else
                SetViewport(_zoom, _offset + delta);
        }

        public void Fit()
        {
            if (_layout == null || _viewSize.Width < 1)
                return;

            var zoom = GetFitZoom();
            var center = _layout.Bounds.Center;
            SetViewport(zoom, new Point(_viewSize.Width * 0.5 - center.X * zoom, _viewSize.Height * 0.5 - center.Y * zoom));
            _isFitted = true;
        }

        public void Pan(Vector delta)
        {
            _isFitted = false;
            SetViewport(_zoom, _offset + delta);
        }

        public void ZoomAt(Point point, double factor)
        {
            _isFitted = false;

            var zoom = Math.Clamp(_zoom * factor, GetMinZoom(), MaxZoom);
            SetViewport(zoom, point + (_offset - point) * (zoom / _zoom));
        }

        public void BringIntoView(string sha)
        {
            var index = _layout?.IndexOf(sha) ?? -1;
            if (index < 0)
                return;

            var pos = ToScreen(_layout.Nodes[index].Position);
            if (new Rect(_viewSize).Deflate(Math.Min(32, _viewSize.Height * 0.2)).Contains(pos))
                return;

            Pan(new Point(_viewSize.Width * 0.5, _viewSize.Height * 0.5) - pos);
        }

        public Point ToScreen(Point position)
        {
            return position * _zoom + _offset;
        }

        private void UpdateMutedLines()
        {
            if (_layout == null || _ownCommits == null)
            {
                MutedLines = null;
                return;
            }

            var muted = new bool[_layout.Lines.Count];
            Array.Fill(muted, true);
            foreach (var node in _layout.Nodes)
            {
                if (muted[node.Line] && _ownCommits.Contains(node.Commit))
                    muted[node.Line] = false;
            }

            MutedLines = muted;
        }

        private double GetFitZoom()
        {
            if (_layout == null)
                return 1;

            // Names of branches need more space on the sides.
            var width = Math.Max(_viewSize.Width - Math.Min(_viewSize.Width * 0.3, 320), 32) / Math.Max(_layout.Bounds.Width, 1);
            var height = Math.Max(_viewSize.Height - 96, 32) / Math.Max(_layout.Bounds.Height, 1);
            return Math.Min(Math.Min(width, height), 1.5);
        }

        private double GetMinZoom()
        {
            return Math.Min(GetFitZoom() * 0.5, 0.5);
        }

        private void SetViewport(double zoom, Point offset)
        {
            _zoom = Math.Clamp(zoom, GetMinZoom(), MaxZoom);

            // A part of the tree is always visible.
            if (_layout != null)
            {
                const double MARGIN = 64;
                var bounds = _layout.Bounds;
                offset = new Point(
                    Math.Clamp(offset.X, MARGIN - bounds.Right * _zoom, Math.Max(MARGIN - bounds.Right * _zoom, _viewSize.Width - MARGIN - bounds.Left * _zoom)),
                    Math.Clamp(offset.Y, MARGIN - bounds.Bottom * _zoom, Math.Max(MARGIN - bounds.Bottom * _zoom, _viewSize.Height - MARGIN - bounds.Top * _zoom)));
            }

            _offset = offset;
            OnPropertyChanged(nameof(Zoom));
            OnPropertyChanged(nameof(ZoomLevel));
        }

        // Uses names from commits, because branches are loaded separately and may be not ready yet.
        private int FindDefaultTip(List<Models.Commit> commits)
        {
            var remotes = new List<string>();
            if (!string.IsNullOrEmpty(_repo.Settings.DefaultRemote))
                remotes.Add(_repo.Settings.DefaultRemote);
            remotes.Add("origin");
            foreach (var remote in _repo.Remotes ?? [])
                remotes.Add(remote.Name);

            var names = new List<string>();
            foreach (var remote in remotes)
            {
                if (ReadDefaultBranch(remote) is { } name)
                    names.Add(name);
            }

            names.AddRange(["main", "master", "trunk", "develop"]);

            foreach (var name in names)
            {
                // The list starts with new commits, so the newest of the local and the remote branches is used.
                var tip = commits.FindIndex(c => c.Decorators.Exists(d =>
                    (d.Type is Models.DecoratorType.CurrentBranchHead or Models.DecoratorType.LocalBranchHead && d.Name.Equals(name, StringComparison.Ordinal)) ||
                    (d.Type is Models.DecoratorType.RemoteBranchHead && remotes.Exists(r => d.Name.Equals($"{r}/{name}", StringComparison.Ordinal)))));
                if (tip >= 0)
                    return tip;
            }

            return Math.Max(commits.FindIndex(c => c.IsCurrentHead), 0);
        }

        private string ReadDefaultBranch(string remote)
        {
            try
            {
                var file = Path.Combine(_repo.GitCommonDir, "refs", "remotes", remote, "HEAD");
                var prefix = $"ref: refs/remotes/{remote}/";
                var content = File.Exists(file) ? File.ReadAllText(file).Trim() : string.Empty;
                return content.StartsWith(prefix, StringComparison.Ordinal) ? content.Substring(prefix.Length) : null;
            }
            catch
            {
                return null;
            }
        }

        private readonly Repository _repo;
        private List<Models.Commit> _source = null;
        private Models.CommitTreeLayout _layout = null;
        private bool[] _mutedLines = null;
        private Models.OwnCommits _ownCommits = null;
        private bool _isLoading = false;
        private bool _isFitted = true;
        private Size _viewSize = new();
        private double _zoom = 1;
        private Point _offset = new();
    }
}
