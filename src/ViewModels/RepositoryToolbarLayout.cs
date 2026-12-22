using System;
using System.Collections.Generic;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Order of buttons on the repository toolbar. Items before `TITLE` are shown on the left of the title, items
    ///     after it on the right. Items of `Menu` are shown in the extra menu that is opened by the `MORE` button.
    /// </summary>
    public class RepositoryToolbarLayout
    {
        public const string TITLE = "title";
        public const string MORE = "more";

        // Both lists are edited only by `Move` and `Reset`, setters are for the JSON serializer.
        public List<string> Main { get; set; } = [.. DEFAULT_MAIN];
        public List<string> Menu { get; set; } = [.. DEFAULT_MENU];

        public event Action Changed;

        public static bool CanBeInMenu(string id)
        {
            return id != TITLE && id != MORE;
        }

        /// <summary>
        ///     Removes unknown and duplicated items of a loaded layout and adds missing ones, so that a new button is never lost.
        /// </summary>
        public void Normalize()
        {
            Main ??= [.. DEFAULT_MAIN];
            Menu ??= [.. DEFAULT_MENU];

            var missing = new HashSet<string>(DEFAULT_MAIN);
            missing.UnionWith(DEFAULT_MENU);

            Main.RemoveAll(x => x == null || !missing.Remove(x));
            Menu.RemoveAll(x => x == null || !CanBeInMenu(x) || !missing.Remove(x));

            if (missing.Contains(TITLE))
                Main.Insert(Main.Count / 2, TITLE);
            if (missing.Contains(MORE))
                Main.Add(MORE);

            foreach (var id in DEFAULT_MAIN)
            {
                if (CanBeInMenu(id) && missing.Contains(id))
                    Menu.Add(id);
            }

            foreach (var id in DEFAULT_MENU)
            {
                if (missing.Contains(id))
                    Menu.Add(id);
            }
        }

        /// <summary>
        ///     Moves an item. `index` is its position after the move.
        /// </summary>
        public bool Move(string id, bool toMenu, int index)
        {
            if (toMenu && !CanBeInMenu(id))
                return false;

            var from = Menu.Contains(id) ? Menu : Main;
            var to = toMenu ? Menu : Main;
            var old = from.IndexOf(id);
            if (old < 0)
                return false;

            index = Math.Clamp(index, 0, from == to ? to.Count - 1 : to.Count);
            if (from == to && old == index)
                return false;

            from.RemoveAt(old);
            to.Insert(index, id);
            Changed?.Invoke();
            return true;
        }

        public void Reset()
        {
            Main = [.. DEFAULT_MAIN];
            Menu = [.. DEFAULT_MENU];
            Changed?.Invoke();
        }

        private static readonly string[] DEFAULT_MAIN =
            ["fetch", "pull", "push", "account", TITLE, "external_tools", MORE];

        private static readonly string[] DEFAULT_MENU =
        [
            "stash", "apply_patch", "new_branch", "git_flow", "git_lfs", "bisect", "custom_actions", "cleanup",
            "logs", "statistics", "navigate_to_head", "focus_current_branch", "configure",
        ];
    }
}
