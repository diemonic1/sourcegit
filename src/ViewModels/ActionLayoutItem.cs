using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     An item of `ActionLayout` in the layout editor.
    /// </summary>
    public class ActionLayoutItem
    {
        public int Index { get; }
        public bool IsInMenu { get; }
        public bool IsDragging { get; }
        public bool IsSeparator { get; }
        public bool IsTitle { get; }
        public bool CanMoveToMenu { get; }
        public bool CanMoveToMain { get; }
        public string Name { get; }
        public Geometry Icon { get; }
        public string MoveTip { get; }

        public ActionLayoutItem(ActionLayout layout, bool isInMenu, int index, bool isDragging)
        {
            var id = (isInMenu ? layout.Menu : layout.Main)[index];
            Index = index;
            IsInMenu = isInMenu;
            IsDragging = isDragging;
            IsSeparator = id == ActionLayout.SEPARATOR;
            if (IsSeparator)
                return;

            var (name, icon) = layout.GetInfo(id);
            IsTitle = id == RepositoryToolbarLayout.TITLE;
            CanMoveToMenu = !isInMenu && layout.CanBeInMenu(id);
            CanMoveToMain = isInMenu;
            Name = App.Text(name).TrimEnd('.', ' ');
            Icon = Application.Current?.FindResource(icon) as Geometry;
            MoveTip = App.Text(isInMenu ? layout.ToMainTipKey : layout.ToMenuTipKey);
        }
    }
}
