using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SourceGit.Views
{
    /// <summary>
    ///     Context menu of a group in the left sidebar: the number of its items and all actions of this group.
    /// </summary>
    public static class SidebarGroupMenu
    {
        public static ContextMenu Create(Control owner, ViewModels.Repository repo, string group)
        {
            var menu = new ContextMenu();

            switch (group)
            {
                case "PinnedBranches":
                    AddCount(owner, menu, group, repo.PinnedBranchTrees?.Count ?? 0);
                    break;
                case "LocalBranches":
                    AddCount(owner, menu, group, repo.LocalBranchesCount);
                    AddSeparator(menu);
                    AddBranchSort(owner, menu, repo.IsSortingLocalBranchByName, v => repo.IsSortingLocalBranchByName = v);
                    break;
                case "Remotes":
                    AddCount(owner, menu, group, repo.Remotes?.Count ?? 0);
                    AddSeparator(menu);
                    AddBranchSort(owner, menu, repo.IsSortingRemoteBranchByName, v => repo.IsSortingRemoteBranchByName = v);
                    AddAction(owner, menu, "AddRemote", "Icons.Remote.Add", repo.AddRemote);
                    break;
                case "Tags":
                    AddCount(owner, menu, group, repo.Tags?.Count ?? 0);
                    AddSeparator(menu);
                    AddSort(owner, menu, "CreatorDate", repo.IsSortingTagsByName, v => repo.IsSortingTagsByName = v);
                    AddLayout(owner, menu, repo.ShowTagsAsTree, v => repo.ShowTagsAsTree = v);
                    AddAction(owner, menu, "AddTag", "Icons.Tag.Add", repo.CreateNewTag);
                    break;
                case "Submodules":
                    var submodules = repo.Submodules?.Count ?? 0;
                    AddCount(owner, menu, group, submodules);
                    AddSeparator(menu);
                    if (submodules > 0)
                    {
                        AddLayout(owner, menu, repo.ShowSubmodulesAsTree, v => repo.ShowSubmodulesAsTree = v);
                        AddAction(owner, menu, "UpdateSubmodules", "Icons.Loading", repo.UpdateSubmodules);
                    }
                    AddAction(owner, menu, "AddSubmodule", "Icons.Submodule.Add", repo.AddSubmodule);
                    break;
                case "Worktrees":
                    var worktrees = repo.Worktrees?.Count ?? 0;
                    AddCount(owner, menu, group, worktrees);
                    AddSeparator(menu);
                    if (worktrees > 0)
                        AddAction(owner, menu, "PruneWorktrees", "Icons.Clean", async () => await repo.PruneWorktreesAsync());
                    AddAction(owner, menu, "AddWorktree", "Icons.Worktree.Add", repo.AddWorktree);
                    break;
            }

            return menu;
        }

        /// <summary>
        ///     Adds a line with the number of items. It is only a label, so it can not be hovered or clicked.
        /// </summary>
        public static void AddCount(Control owner, ContextMenu menu, string group, int count)
        {
            // The style of disabled menu items makes the text too dim, so the label has its own color.
            var label = new TextBlock() { Text = App.Text($"SidebarMenu.Count.{group}", count), FontWeight = FontWeight.Bold };
            label[!TextBlock.ForegroundProperty] = label.GetResourceObservable("Brush.FG2").ToBinding();

            var item = new MenuItem();
            item.Header = label;
            item.Icon = owner.CreateMenuIcon("Icons.Info");
            item.IsEnabled = false;
            item.Opacity = 1;
            menu.Items.Add(item);
        }

        public static void AddSeparator(ContextMenu menu)
        {
            menu.Items.Add(new MenuItem() { Header = "-" });
        }

        private static void AddBranchSort(Control owner, ContextMenu menu, bool byName, Action<bool> setByName)
        {
            AddSort(owner, menu, "CommitterDate", byName, setByName);
        }

        private static void AddSort(Control owner, ContextMenu menu, string dateKey, bool byName, Action<bool> setByName)
        {
            var sort = CreateItem(owner, "Sort", byName ? "Icons.OrderByName" : "Icons.OrderByTime", PlacementMode.Top);
            sort.Items.Add(CreateOption(owner, "Sort.ByName", byName, () => setByName(true)));
            sort.Items.Add(CreateOption(owner, $"Sort.By{dateKey}", !byName, () => setByName(false)));
            menu.Items.Add(sort);
        }

        private static void AddLayout(Control owner, ContextMenu menu, bool asTree, Action<bool> setAsTree)
        {
            var layout = CreateItem(owner, "Layout", asTree ? "Icons.Tree" : "Icons.List", PlacementMode.Top);
            layout.Items.Add(CreateOption(owner, "Layout.List", !asTree, () => setAsTree(false)));
            layout.Items.Add(CreateOption(owner, "Layout.Tree", asTree, () => setAsTree(true)));
            menu.Items.Add(layout);
        }

        private static void AddAction(Control owner, ContextMenu menu, string key, string icon, Action action)
        {
            var item = CreateItem(owner, key, icon, PlacementMode.Right);
            item.Click += (_, e) =>
            {
                action();
                e.Handled = true;
            };
            menu.Items.Add(item);
        }

        private static MenuItem CreateOption(Control owner, string key, bool isActive, Action select)
        {
            var item = CreateItem(owner, key, isActive ? "Icons.Check" : null, PlacementMode.Right);
            item.Click += (_, e) =>
            {
                if (!isActive)
                    select();
                e.Handled = true;
            };
            return item;
        }

        private static MenuItem CreateItem(Control owner, string key, string icon, PlacementMode tipPlacement)
        {
            var item = new MenuItem();
            item.Header = App.Text($"SidebarMenu.{key}");
            if (icon != null)
                item.Icon = owner.CreateMenuIcon(icon);

            ToolTip.SetTip(item, App.Text($"SidebarMenu.{key}.Tip"));
            ToolTip.SetPlacement(item, tipPlacement);
            return item;
        }
    }
}
