using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace SourceGit.Views
{
    /// <summary>
    ///     Puts buttons of the toolbar to their places from `ViewModels.RepositoryToolbarLayout`. `Tag` of every button is
    ///     its id in the layout.
    /// </summary>
    public partial class RepositoryToolbar
    {
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ViewModels.Preferences.Instance.RepositoryToolbar.Changed += ApplyLayout;
            ApplyLayout();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            ViewModels.Preferences.Instance.RepositoryToolbar.Changed -= ApplyLayout;
            _menuFlyout.Hide();
            base.OnDetachedFromVisualTree(e);
        }

        private void InitializeLayout()
        {
            foreach (var child in ItemsPanel.Children)
            {
                if (child.Tag is string id)
                    _items.Add(id, child);
            }

            _menuFlyout.Content = _menuPanel;
            _menuPanel.AddHandler(Button.ClickEvent, (_, _) => CloseMenuLater(), handledEventsToo: true);
            _menuPanel.AddHandler(ContextRequestedEvent, (_, e) =>
            {
                if (e.Handled)
                    CloseMenuLater();
            }, handledEventsToo: true);
        }

        private void ApplyLayout()
        {
            _menuFlyout.Hide();
            ItemsPanel.Children.Clear();
            _menuPanel.Children.Clear();

            var layout = ViewModels.Preferences.Instance.RepositoryToolbar;
            foreach (var id in layout.Main)
                AddItem(ItemsPanel, id, false);
            foreach (var id in layout.Menu)
                AddItem(_menuPanel, id, true);

            // Nothing to show in the menu.
            _items[ViewModels.RepositoryToolbarLayout.MORE].IsVisible = layout.Menu.Count > 0;
        }

        private void AddItem(Panel panel, string id, bool isInMenu)
        {
            if (_items.TryGetValue(id, out var item))
            {
                item.Classes.Set("in_menu", isInMenu);
                panel.Children.Add(item);
            }
        }

        private void OpenMoreMenu(object sender, RoutedEventArgs e)
        {
            // Some of buttons are hidden for bare repositories.
            var isBare = DataContext is ViewModels.Repository { IsBare: true };
            var count = 0;
            foreach (var child in _menuPanel.Children)
            {
                if (!isBare || !NOT_FOR_BARE.Contains(child.Tag as string))
                    count++;
            }

            _menuPanel.Columns = Math.Clamp(count, 1, 4);
            _menuFlyout.ShowAt(MoreButton);
            e.Handled = true;
        }

        // The menu is closed after the event is completely handled, because its buttons lose their `DataContext` with it.
        private void CloseMenuLater()
        {
            Dispatcher.UIThread.Post(_menuFlyout.Hide);
        }

        // A button in the menu disappears on click, so its own menu is opened under the button of the menu.
        private Control GetMenuTarget(Control button)
        {
            if (!button.Classes.Contains("in_menu"))
                return button;

            _menuFlyout.Hide();
            return MoreButton;
        }

        private static readonly HashSet<string> NOT_FOR_BARE = ["pull", "stash", "apply_patch", "git_flow", "git_lfs", "bisect"];

        private readonly Dictionary<string, Control> _items = [];
        private readonly UniformGrid _menuPanel = new() { Margin = new Thickness(8) };
        private readonly Flyout _menuFlyout = new() { Placement = PlacementMode.Bottom };
    }
}
