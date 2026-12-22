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
            if (commit != null && DataContext is ViewModels.Histories histories)
                Tip.Show(histories, commit, pos);
            else
                Tip.Hide();
        }

        private void OnFit(object sender, RoutedEventArgs e)
        {
            (DataContext as ViewModels.Histories)?.Tree.Fit();
            e.Handled = true;
        }
    }
}
