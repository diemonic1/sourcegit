using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;

namespace SourceGit.Views
{
    /// <summary>
    ///     Information about the commit under the mouse, the same for the list and for the tree of commits.
    /// </summary>
    public partial class CommitTip : Popup
    {
        public CommitTip()
        {
            InitializeComponent();

            _timer = new DispatcherTimer() { Interval = TimeSpan.FromMilliseconds(100) };
            _timer.Tick += (_, _) => LoadDescription();
        }

        public void Show(ViewModels.Histories histories, Models.Commit commit, Point pos)
        {
            _histories = histories;
            _commit = commit;

            TxtSubject.Text = commit.Subject;
            TxtAuthor.Text = $"{commit.Author.Name} <{commit.Author.Email}>";
            TxtDate.Text = Models.DateTimeFormat.Format(commit.AuthorTime);
            TxtSHA.Text = commit.SHA;
            TxtParentsName.Text = App.Text(commit.Parents.Count > 1 ? "CommitTip.Parents" : "CommitTip.Parent");
            TxtParentsName.IsVisible = commit.Parents.Count > 0;

            var parents = new List<Models.Commit>();
            foreach (var sha in commit.Parents)
                parents.Add(histories.Commits.Find(x => x.SHA.Equals(sha, StringComparison.Ordinal)) ?? new Models.Commit() { SHA = sha });
            Parents.ItemsSource = parents;

            // It needs a new process, so it is not started for commits that the mouse only passes by.
            _timer.Stop();
            SetDescription(histories.FindDescription(commit.SHA));
            if (histories.FindDescription(commit.SHA) == null)
                _timer.Start();

            // The size of the cursor.
            PlacementRect = new Rect(pos.X, pos.Y - 4, 1, 18);
            IsOpen = true;
        }

        public void Hide()
        {
            _timer.Stop();
            _commit = null;
            IsOpen = false;
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            Hide();
            base.OnDetachedFromVisualTree(e);
        }

        private async void LoadDescription()
        {
            _timer.Stop();
            if (_commit is not { } commit)
                return;

            var description = await _histories.LoadDescriptionAsync(commit.SHA);
            if (_commit == commit)
                SetDescription(description);
        }

        private void SetDescription(string description)
        {
            TxtDescription.Text = description ?? string.Empty;
            TxtDescription.IsVisible = !string.IsNullOrEmpty(description);
        }

        private readonly DispatcherTimer _timer;
        private ViewModels.Histories _histories = null;
        private Models.Commit _commit = null;
    }
}
