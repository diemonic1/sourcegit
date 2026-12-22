using System.Collections.Generic;

using Avalonia.Controls;

namespace SourceGit.Views
{
    public static class ContextMenuLayoutExtensions
    {
        /// <summary>
        ///     Rearranges a filled menu. Items are found by `Name`, that is an id in the layout. Items without it keep their
        ///     places: above all others if they were added before them, below otherwise.
        /// </summary>
        public static void ApplyLayout(this ContextMenu menu, Control owner, ViewModels.ContextMenuLayout layout)
        {
            var named = new Dictionary<string, MenuItem>();
            var top = new List<MenuItem>();
            var bottom = new List<MenuItem>();
            var ids = new HashSet<string>(layout.Main);
            ids.UnionWith(layout.Menu);

            foreach (var item in menu.Items)
            {
                if (item is not MenuItem menuItem)
                    continue;

                if (menuItem.Name is { } id && ids.Contains(id))
                    named[id] = menuItem;
                else if (named.Count == 0)
                    top.Add(menuItem);
                else if (menuItem.Header is not "-")
                    bottom.Add(menuItem);
            }

            menu.Items.Clear();

            var more = new MenuItem();
            more.Header = App.Text("MenuLayout.More");
            more.Icon = owner.CreateMenuIcon("Icons.More");
            Fill(more.Items, layout.Menu, named);
            if (more.Items.Count > 0)
                named[ViewModels.ActionLayout.MORE] = more;

            foreach (var item in top)
                menu.Items.Add(item);

            Fill(menu.Items, layout.Main, named);

            if (bottom.Count > 0)
            {
                menu.Items.Add(new MenuItem() { Header = "-" });
                foreach (var item in bottom)
                    menu.Items.Add(item);
            }
        }

        // Many items are not always available, so separators are added only between shown ones.
        private static void Fill(ItemCollection target, List<string> ids, Dictionary<string, MenuItem> named)
        {
            var hasItems = false;
            var needSeparator = false;
            foreach (var id in ids)
            {
                if (id == ViewModels.ActionLayout.SEPARATOR)
                {
                    needSeparator = hasItems;
                }
                else if (named.TryGetValue(id, out var item))
                {
                    if (needSeparator)
                        target.Add(new MenuItem() { Header = "-" });

                    target.Add(item);
                    hasItems = true;
                    needSeparator = false;
                }
            }
        }
    }
}
