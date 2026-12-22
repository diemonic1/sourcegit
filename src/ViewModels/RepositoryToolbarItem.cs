using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     An item of `RepositoryToolbarLayout` in the layout editor.
    /// </summary>
    public class RepositoryToolbarItem
    {
        public string Id { get; }
        public string Name { get; }
        public Geometry Icon { get; }
        public bool IsInMenu { get; }
        public bool IsTitle => Id == RepositoryToolbarLayout.TITLE;
        public bool IsDragging { get; }
        public bool CanMoveToMenu => !IsInMenu && RepositoryToolbarLayout.CanBeInMenu(Id);

        public RepositoryToolbarItem(string id, bool isInMenu, bool isDragging)
        {
            var (name, icon) = INFO[id];
            Id = id;
            Name = App.Text(name);
            Icon = Application.Current?.FindResource(icon) as Geometry;
            IsInMenu = isInMenu;
            IsDragging = isDragging;
        }

        private static readonly Dictionary<string, (string Name, string Icon)> INFO = new()
        {
            [RepositoryToolbarLayout.TITLE] = ("RepositoryToolbar.Title", "Icons.Repositories"),
            [RepositoryToolbarLayout.MORE] = ("RepositoryToolbar.More", "Icons.MoreGrid"),
            ["fetch"] = ("Fetch", "Icons.Fetch"),
            ["pull"] = ("Pull", "Icons.Pull"),
            ["push"] = ("Push", "Icons.Push"),
            ["account"] = ("RepositoryToolbar.Account", "Icons.User"),
            ["external_tools"] = ("Repository.OpenWithExternalTools", "Icons.OpenWith"),
            ["stash"] = ("Stash", "Icons.Stashes.Add"),
            ["apply_patch"] = ("Apply.Title", "Icons.ApplyPatch"),
            ["new_branch"] = ("Repository.NewBranch", "Icons.Branch.Add"),
            ["git_flow"] = ("GitFlow", "Icons.GitFlow"),
            ["git_lfs"] = ("GitLFS", "Icons.LFS"),
            ["bisect"] = ("Bisect", "Icons.Bisect"),
            ["custom_actions"] = ("RepositoryToolbar.CustomActions", "Icons.Action"),
            ["cleanup"] = ("Repository.Clean", "Icons.Clean"),
            ["logs"] = ("Repository.ViewLogs", "Icons.Logs"),
            ["statistics"] = ("Repository.Statistics", "Icons.Statistics"),
            ["navigate_to_head"] = ("Repository.NavigateToCurrentHead", "Icons.Target"),
            ["focus_current_branch"] = ("RepositoryToolbar.FocusOnCurrentBranch", "Icons.Magic"),
            ["configure"] = ("Repository.Configure", "Icons.Settings"),
        };
    }
}
