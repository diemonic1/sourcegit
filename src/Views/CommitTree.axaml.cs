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
            if (commit == null)
            {
                CommitTip.IsOpen = false;
                return;
            }

            CommitTipSubject.Text = commit.Subject;
            CommitTipAuthor.Text = $"{commit.Author.Name} <{commit.Author.Email}>";
            CommitTipTime.Text = Models.DateTimeFormat.Format(commit.AuthorTime);
            CommitTipSHA.Text = commit.SHA;

            // The size of the cursor.
            CommitTip.PlacementRect = new Rect(pos.X, pos.Y - 4, 1, 18);
            CommitTip.IsOpen = true;
        }

        private void OnFit(object sender, RoutedEventArgs e)
        {
            (DataContext as ViewModels.Histories)?.Tree.Fit();
            e.Handled = true;
        }
    }
}
