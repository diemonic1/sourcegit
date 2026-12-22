using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    /// <summary>
    ///     Editor of `ViewModels.RepositoryToolbarLayout`. Items are moved by dragging, the toolbar changes at once.
    /// </summary>
    public partial class RepositoryToolbarLayoutEditor : UserControl
    {
        public RepositoryToolbarLayoutEditor()
        {
            InitializeComponent();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // Names depend on the language, that could have been changed on another page.
            Refresh();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            if (_draggingId == null)
                return;

            foreach (var (area, list, isMenu) in new[] { (MainArea, MainList, false), (MenuArea, MenuList, true) })
            {
                if (!new Rect(area.Bounds.Size).Contains(e.GetPosition(area)))
                    continue;

                var index = (int)(e.GetPosition(list).Y / ITEM_HEIGHT);
                if (Layout.Move(_draggingId, isMenu, index))
                    Refresh();
                break;
            }

            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            if (_draggingId != null)
            {
                e.Pointer.Capture(null);
                StopDragging();
                e.Handled = true;
            }
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            StopDragging();
        }

        private static ViewModels.RepositoryToolbarLayout Layout => ViewModels.Preferences.Instance.RepositoryToolbar;

        private void OnItemPressed(object sender, PointerPressedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.RepositoryToolbarItem item } &&
                e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                // Items are created again after every move, so the whole editor captures the pointer.
                e.Pointer.Capture(this);
                _draggingId = item.Id;
                Refresh();
                e.Handled = true;
            }
        }

        private void OnMoveToMenu(object sender, RoutedEventArgs e)
        {
            MoveToEnd(sender, true);
            e.Handled = true;
        }

        private void OnMoveToMain(object sender, RoutedEventArgs e)
        {
            MoveToEnd(sender, false);
            e.Handled = true;
        }

        private void OnReset(object sender, RoutedEventArgs e)
        {
            Layout.Reset();
            Refresh();
            e.Handled = true;
        }

        private void MoveToEnd(object sender, bool toMenu)
        {
            if (sender is Control { DataContext: ViewModels.RepositoryToolbarItem item } &&
                Layout.Move(item.Id, toMenu, int.MaxValue))
                Refresh();
        }

        private void StopDragging()
        {
            if (_draggingId != null)
            {
                _draggingId = null;
                Refresh();
            }
        }

        private void Refresh()
        {
            MainList.ItemsSource = CreateItems(Layout.Main, false);
            MenuList.ItemsSource = CreateItems(Layout.Menu, true);
        }

        private List<ViewModels.RepositoryToolbarItem> CreateItems(List<string> ids, bool isInMenu)
        {
            var items = new List<ViewModels.RepositoryToolbarItem>();
            foreach (var id in ids)
                items.Add(new(id, isInMenu, id == _draggingId));
            return items;
        }

        // Same as in styles.
        private const double ITEM_HEIGHT = 26;

        private string _draggingId = null;
    }
}
