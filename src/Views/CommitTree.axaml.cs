using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    /// <summary>
    ///     A tree of commits with zoom controls. `DataContext` must be `ViewModels.Histories`.
    /// </summary>
    public partial class CommitTree : UserControl
    {
        public event EventHandler<Models.Commit> CommitContextRequested;

        public CommitTree()
        {
            InitializeComponent();
            TreeCanvas.HoveredChanged += OnHoveredChanged;
            TreeCanvas.ContextMenuRequested += commit => CommitContextRequested?.Invoke(this, commit);
        }

        private void OnHoveredChanged(Models.Commit commit, Point pos)
        {
            CommitTip.IsVisible = commit != null;
            if (commit == null)
                return;

            CommitTipSubject.Text = commit.Subject;
            CommitTipAuthor.Text = $"{commit.Author.Name} <{commit.Author.Email}>";
            CommitTipTime.Text = Models.DateTimeFormat.Format(commit.AuthorTime);
            CommitTipSHA.Text = commit.SHA;

            // Below the commit, or above it if there is no space.
            CommitTip.Measure(Size.Infinity);
            var size = CommitTip.DesiredSize;
            var x = Math.Clamp(pos.X + 16, 4, Math.Max(4, Bounds.Width - size.Width - 4));
            var y = pos.Y + 20 + size.Height < Bounds.Height ? pos.Y + 20 : Math.Max(4, pos.Y - 20 - size.Height);
            CommitTip.Margin = new Thickness(x, y, 0, 0);
        }

        private void OnFit(object sender, RoutedEventArgs e)
        {
            (DataContext as ViewModels.Histories)?.Tree.Fit();
            e.Handled = true;
        }
    }
}
