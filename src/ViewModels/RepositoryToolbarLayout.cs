using System.Collections.Generic;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Order of buttons on the repository toolbar. Items before `TITLE` are shown on the left of the title, items
    ///     after it on the right. Items of `Menu` are shown in the extra menu that is opened by the `MORE` button.
    /// </summary>
    public class RepositoryToolbarLayout : ActionLayout
    {
        public const string TITLE = "title";

        public override string TipKey => "LookAndFeel.Toolbar.Tip";
        public override string MainTitleKey => "LookAndFeel.Toolbar.Main";
        public override string MenuTitleKey => "LookAndFeel.Toolbar.Menu";
        public override string ToMainTipKey => "LookAndFeel.Toolbar.ToMain";
        public override string ToMenuTipKey => "LookAndFeel.Toolbar.ToMenu";

        public RepositoryToolbarLayout() : base(DEFAULT_MAIN, DEFAULT_MENU)
        {
        }

        public override (string Name, string Icon) GetInfo(string id)
        {
            return INFO[id];
        }

        public override bool CanBeInMenu(string id)
        {
            return id != TITLE && id != MORE;
        }

        private static readonly string[] DEFAULT_MAIN =
            ["fetch", "pull", "push", "account", TITLE, "external_tools", MORE];

        private static readonly string[] DEFAULT_MENU =
        [
            "stash", "apply_patch", "new_branch", "git_flow", "git_lfs", "bisect", "custom_actions", "cleanup",
            "logs", "statistics", "navigate_to_head", "focus_current_branch", "configure",
        ];

        private static readonly Dictionary<string, (string Name, string Icon)> INFO = new()
        {
            [TITLE] = ("RepositoryToolbar.Title", "Icons.Repositories"),
            [MORE] = ("RepositoryToolbar.More", "Icons.MoreGrid"),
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
