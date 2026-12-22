using System.Collections.Generic;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Order of items in a context menu. Ids are names of menu items. Items of `Menu` are shown in the submenu of the
    ///     `MORE` item. It is applied by `Views.ContextMenuLayoutExtensions`.
    /// </summary>
    public abstract class ContextMenuLayout : ActionLayout
    {
        public override string TipKey => "MenuLayout.Tip";
        public override string MainTitleKey => "MenuLayout.Main";
        public override string MenuTitleKey => "MenuLayout.Menu";
        public override string ToMainTipKey => "MenuLayout.ToMain";
        public override string ToMenuTipKey => "MenuLayout.ToMenu";
        public override bool HasSeparators => true;

        protected ContextMenuLayout(string[] defaultMain, string[] defaultMenu) : base(defaultMain, defaultMenu)
        {
        }

        public override (string Name, string Icon) GetInfo(string id)
        {
            return INFO[id];
        }

        protected override int GetEnd(bool ofMenu)
        {
            // Keeps the extra menu at the bottom, together with the separator above it.
            if (!ofMenu && Main.Count > 0 && Main[^1] == MORE)
                return Main.Count > 1 && Main[^2] == SEPARATOR ? Main.Count - 2 : Main.Count - 1;

            return base.GetEnd(ofMenu);
        }

        private static readonly Dictionary<string, (string Name, string Icon)> INFO = new()
        {
            [MORE] = ("MenuLayout.More", "Icons.More"),
            ["archive"] = ("Archive", "Icons.Archive"),
            ["checkout"] = ("MenuLayout.Checkout", "Icons.Check"),
            ["checkout_as_worktree"] = ("MenuLayout.CheckoutAsWorktree", "Icons.Worktree.Add"),
            ["checkout_commit"] = ("CommitCM.Checkout", "Icons.Detached"),
            ["cherry_pick"] = ("CommitCM.CherryPick", "Icons.CherryPick"),
            ["compare_with"] = ("MenuLayout.CompareWith", "Icons.Compare"),
            ["compare_with_head"] = ("BranchCM.CompareWithHead", "Icons.Compare"),
            ["compare_with_upstream"] = ("MenuLayout.CompareWithUpstream", "Icons.Compare"),
            ["compare_with_worktree"] = ("CommitCM.CompareWithWorktree", "Icons.Compare"),
            ["copy"] = ("Copy", "Icons.Copy"),
            ["copy_name"] = ("BranchCM.CopyName", "Icons.Copy"),
            ["create_branch"] = ("CreateBranch", "Icons.Branch.Add"),
            ["create_pr"] = ("BranchCM.CreatePR", "Icons.CreatePR"),
            ["create_tag"] = ("CreateTag", "Icons.Tag.Add"),
            ["custom_action"] = ("RepositoryToolbar.CustomActions", "Icons.Action"),
            ["delete"] = ("MenuLayout.Delete", "Icons.Clear"),
            ["edit_description"] = ("MenuLayout.EditDescription", "Icons.Edit"),
            ["fast_forward"] = ("MenuLayout.FastForward", "Icons.FastForward"),
            ["fetch_into"] = ("MenuLayout.FetchInto", "Icons.Fetch"),
            ["git_flow_finish"] = ("MenuLayout.GitFlowFinish", "Icons.GitFlow.Finish"),
            ["interactive_rebase"] = ("CommitCM.InteractiveRebase", "Icons.InteractiveRebase"),
            ["merge"] = ("MenuLayout.Merge", "Icons.Merge"),
            ["pin"] = ("MenuLayout.Pin", "Icons.Pin"),
            ["pull"] = ("Pull", "Icons.Pull"),
            ["push"] = ("Push", "Icons.Push"),
            ["push_revision"] = ("MenuLayout.PushRevision", "Icons.Push"),
            ["rebase"] = ("MenuLayout.Rebase", "Icons.Rebase"),
            ["rename"] = ("MenuLayout.Rename", "Icons.Rename"),
            ["reset"] = ("MenuLayout.Reset", "Icons.Reset"),
            ["reset_to_selected"] = ("MenuLayout.ResetToSelected", "Icons.Reset"),
            ["revert"] = ("CommitCM.Revert", "Icons.Undo"),
            ["save_as_patch"] = ("CommitCM.SaveAsPatch", "Icons.Save"),
            ["tracking"] = ("BranchCM.Tracking", "Icons.Track"),
            ["undo_commit"] = ("BranchCM.UndoCommit", "Icons.Undo"),
            ["unset_upstream"] = ("MenuLayout.UnsetUpstream", "Icons.Undo"),
        };
    }

    public class LocalBranchMenuLayout : ContextMenuLayout
    {
        protected override string OldDefault =>
            "checkout - pull fetch_into push undo_commit merge - git_flow_finish reset_to_selected - compare_with_head compare_with_upstream compare_with - rename copy_name delete - create_branch - custom_action - more | " +
            "checkout_as_worktree - fast_forward rebase interactive_rebase - pin edit_description - create_tag create_pr - tracking unset_upstream - archive";

        public LocalBranchMenuLayout() : base(DEFAULT_MAIN, DEFAULT_MENU)
        {
        }

        private static readonly string[] DEFAULT_MAIN =
        [
            "checkout", SEPARATOR,
            "pull", "fetch_into", "push", "undo_commit", "merge", SEPARATOR,
            "git_flow_finish", "reset_to_selected", SEPARATOR,
            "compare_with_head", "compare_with_upstream", "compare_with", SEPARATOR,
            "rename", "copy_name", SEPARATOR,
            "create_branch", SEPARATOR,
            "delete", SEPARATOR,
            "custom_action", SEPARATOR,
            MORE,
        ];

        private static readonly string[] DEFAULT_MENU =
        [
            "checkout_as_worktree", SEPARATOR,
            "fast_forward", "rebase", "interactive_rebase", SEPARATOR,
            "pin", "edit_description", SEPARATOR,
            "create_tag", "create_pr", SEPARATOR,
            "tracking", "unset_upstream", SEPARATOR,
            "archive",
        ];
    }

    public class RemoteBranchMenuLayout : ContextMenuLayout
    {
        protected override string OldDefault =>
            "checkout - pull merge - compare_with_head compare_with - copy_name delete - create_branch - custom_action - more | " +
            "checkout_as_worktree - rebase interactive_rebase - edit_description - create_tag create_pr - archive";

        public RemoteBranchMenuLayout() : base(DEFAULT_MAIN, DEFAULT_MENU)
        {
        }

        private static readonly string[] DEFAULT_MAIN =
        [
            "checkout", SEPARATOR,
            "pull", "merge", SEPARATOR,
            "compare_with_head", "compare_with", SEPARATOR,
            "rename", "copy_name", SEPARATOR,
            "create_branch", SEPARATOR,
            "delete", SEPARATOR,
            "custom_action", SEPARATOR,
            MORE,
        ];

        private static readonly string[] DEFAULT_MENU =
        [
            "checkout_as_worktree", SEPARATOR,
            "rebase", "interactive_rebase", SEPARATOR,
            "edit_description", SEPARATOR,
            "create_tag", "create_pr", SEPARATOR,
            "archive",
        ];
    }

    public class CommitMenuLayout : ContextMenuLayout
    {
        public CommitMenuLayout() : base(DEFAULT_MAIN, DEFAULT_MENU)
        {
        }

        private static readonly string[] DEFAULT_MAIN =
        [
            "create_branch", SEPARATOR,
            "reset", "rebase", "merge", "cherry_pick", "revert", "checkout_commit", SEPARATOR,
            "push_revision", SEPARATOR,
            "compare_with_head", "compare_with_worktree", SEPARATOR,
            "custom_action", SEPARATOR,
            "copy", SEPARATOR,
            MORE,
        ];

        private static readonly string[] DEFAULT_MENU =
        [
            "create_tag", SEPARATOR,
            "interactive_rebase", SEPARATOR,
            "save_as_patch", "archive",
        ];
    }
}
