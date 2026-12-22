using Avalonia.Controls;

namespace SourceGit.Views
{
    public static class UndoCommitMenu
    {
        /// <summary>
        ///     Creates a menu item to undo the last commit. Returns null if the branch has nothing to undo.
        /// </summary>
        public static MenuItem CreateUndoCommitMenuItem(this Control control, ViewModels.Repository repo, Models.Branch branch)
        {
            if (repo.IsBare || !branch.IsCurrent || branch.IsDetachedHead)
                return null;

            if (!string.IsNullOrEmpty(branch.Upstream) && !branch.IsUpstreamGone && branch.Ahead.Count == 0)
                return null;

            var target = new Commands.UndoCommit(repo.FullPath).GetTarget();
            if (target == null)
                return null;

            var undo = new MenuItem() { Name = "undo_commit" };
            undo.Header = App.Text("BranchCM.UndoCommit");
            undo.Icon = control.CreateMenuIcon("Icons.Undo");
            undo.IsEnabled = !target.IsMerge && repo.InProgressContext == null;
            undo.Click += async (_, e) =>
            {
                e.Handled = true;
                await repo.WorkingCopy.UndoLastCommitAsync(target.SHA);
            };

            if (!undo.IsEnabled)
            {
                ToolTip.SetTip(undo, App.Text(target.IsMerge ? "BranchCM.UndoCommit.Merge" : "BranchCM.UndoCommit.InProgress"));
                ToolTip.SetShowOnDisabled(undo, true);
            }

            return undo;
        }
    }
}
