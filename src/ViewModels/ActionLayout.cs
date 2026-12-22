using System;
using System.Collections.Generic;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     User-defined order of actions, that are split into the main list and the extra menu.
    /// </summary>
    public abstract class ActionLayout
    {
        public const string MORE = "more";
        public const string SEPARATOR = "-";

        // Both lists are edited only by methods of this class, setters are for the JSON serializer.
        public List<string> Main { get; set; }
        public List<string> Menu { get; set; }

        public event Action Changed;

        // Keys of texts for the editor.
        public abstract string TipKey { get; }
        public abstract string MainTitleKey { get; }
        public abstract string MenuTitleKey { get; }
        public abstract string ToMainTipKey { get; }
        public abstract string ToMenuTipKey { get; }

        public virtual bool HasSeparators => false;

        /// <summary>
        ///     Previous default order. A saved layout that is equal to it was not changed by the user, so it is replaced
        ///     with the current default.
        /// </summary>
        protected virtual string OldDefault => null;

        protected ActionLayout(string[] defaultMain, string[] defaultMenu)
        {
            _defaultMain = defaultMain;
            _defaultMenu = defaultMenu;
            Main = [.. defaultMain];
            Menu = [.. defaultMenu];
        }

        /// <summary>
        ///     Keys of the name and the icon of an action.
        /// </summary>
        public abstract (string Name, string Icon) GetInfo(string id);

        public virtual bool CanBeInMenu(string id)
        {
            return id != MORE;
        }

        /// <summary>
        ///     Removes unknown and duplicated items of a loaded layout and adds missing ones, so that a new action is never lost.
        /// </summary>
        public void Normalize()
        {
            Main ??= [.. _defaultMain];
            Menu ??= [.. _defaultMenu];

            if ($"{string.Join(' ', Main)} | {string.Join(' ', Menu)}" == OldDefault)
            {
                Main = [.. _defaultMain];
                Menu = [.. _defaultMenu];
            }

            var missing = new HashSet<string>(_defaultMain);
            missing.UnionWith(_defaultMenu);
            missing.Remove(SEPARATOR);

            Main.RemoveAll(x => !IsSeparator(x) && (x == null || !missing.Remove(x)));
            Menu.RemoveAll(x => !IsSeparator(x) && (x == null || !CanBeInMenu(x) || !missing.Remove(x)));

            foreach (var id in _defaultMain)
            {
                if (!missing.Contains(id))
                    continue;

                if (CanBeInMenu(id))
                    Menu.Add(id);
                else if (id == MORE)
                    Main.Add(id);
                else
                    Main.Insert(Main.Count / 2, id);
            }

            foreach (var id in _defaultMenu)
            {
                if (missing.Contains(id))
                    Menu.Add(id);
            }
        }

        /// <summary>
        ///     Moves an item. `to` is its position after the move.
        /// </summary>
        public bool Move(bool fromMenu, int from, bool toMenu, int to)
        {
            var source = fromMenu ? Menu : Main;
            var target = toMenu ? Menu : Main;
            if (from < 0 || from >= source.Count || (toMenu && !CanBeInMenu(source[from])))
                return false;

            to = Math.Clamp(to, 0, source == target ? target.Count - 1 : target.Count);
            if (source == target && from == to)
                return false;

            var id = source[from];
            source.RemoveAt(from);
            target.Insert(to, id);
            Changed?.Invoke();
            return true;
        }

        public bool MoveToEnd(bool fromMenu, int from, bool toMenu)
        {
            return Move(fromMenu, from, toMenu, GetEnd(toMenu));
        }

        /// <summary>
        ///     Returns the position of the new separator.
        /// </summary>
        public int AddSeparator(bool toMenu)
        {
            var index = GetEnd(toMenu);
            (toMenu ? Menu : Main).Insert(index, SEPARATOR);
            Changed?.Invoke();
            return index;
        }

        public void RemoveSeparator(bool fromMenu, int index)
        {
            var list = fromMenu ? Menu : Main;
            if (index >= 0 && index < list.Count && list[index] == SEPARATOR)
            {
                list.RemoveAt(index);
                Changed?.Invoke();
            }
        }

        public void Reset()
        {
            Main = [.. _defaultMain];
            Menu = [.. _defaultMenu];
            Changed?.Invoke();
        }

        protected virtual int GetEnd(bool ofMenu)
        {
            return ofMenu ? Menu.Count : Main.Count;
        }

        private bool IsSeparator(string id)
        {
            return HasSeparators && id == SEPARATOR;
        }

        private readonly string[] _defaultMain;
        private readonly string[] _defaultMenu;
    }
}
