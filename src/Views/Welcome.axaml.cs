using System;
using System.IO;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public class RepositoryTreeNodeToggleButton : ToggleButton
    {
        protected override Type StyleKeyOverride => typeof(ToggleButton);

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed &&
                DataContext is ViewModels.RepositoryNode { IsRepository: false } node)
                ViewModels.Welcome.Instance.ToggleNodeIsExpanded(node);

            e.Handled = true;
        }
    }

    public class RepositoryListBox : ListBoxEx
    {
        protected override Type StyleKeyOverride => typeof(ListBox);

        // Rows are marked as selected only while the keyboard is used.
        public bool IsKeyboardUsed
        {
            set => Classes.Set("keyboard", value);
        }

        public RepositoryListBox()
        {
            AddHandler(PointerPressedEvent, (_, _) => IsKeyboardUsed = false, RoutingStrategies.Tunnel);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.Home or Key.End or Key.PageUp or Key.PageDown)
                IsKeyboardUsed = true;

            if (SelectedItem is ViewModels.RepositoryNode node && e.KeyModifiers == KeyModifiers.None)
            {
                if (e.Key is Key.Left)
                {
                    if (node.IsExpanded)
                        ViewModels.Welcome.Instance.ToggleNodeIsExpanded(node);
                    else if (FindParent(node) is { } parent)
                        Select(parent);

                    e.Handled = true;
                }
                else if (e.Key is Key.Right && node.SubNodes.Count > 0)
                {
                    if (!node.IsExpanded)
                        ViewModels.Welcome.Instance.ToggleNodeIsExpanded(node);
                    else
                        Select(node.SubNodes[0]);
                }
            }

            if (!e.Handled)
                base.OnKeyDown(e);
        }

        private ViewModels.RepositoryNode FindParent(ViewModels.RepositoryNode item)
        {
            if (item.Depth == 0)
                return null;

            var idx = Items.IndexOf(item);
            if (idx < 1)
                return null;

            for (var i = idx - 1; i >= 0; i--)
            {
                if (Items[i] is ViewModels.RepositoryNode node && node.Depth < item.Depth)
                    return node;
            }

            return null;
        }
    }

    public partial class Welcome : UserControl
    {
        public Welcome()
        {
            InitializeComponent();
        }

        protected override async void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            SearchBox.Focus(NavigationMethod.Directional);
            _ = ViewModels.RepositorySizes.UpdateAsync();
            _ = ViewModels.RepositoryVisibilities.UpdateAsync();
            if (ViewModels.Preferences.Instance.CheckRepositoryStatusOnWelcome)
            {
                // Repositories changed in other tabs do not wait for the rest of the list.
                ViewModels.RepositoryStatusSync.RefreshOutdated();
                await ViewModels.Welcome.Instance.UpdateStatusAsync(false, ViewModels.Welcome.Instance.StatusCheckCancellationToken);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (!e.Handled && e.KeyModifiers == KeyModifiers.None)
            {
                var tree = TreeContainer.ItemCount > 0 ? TreeContainer : RightTreeContainer;
                var selected = TreeContainer.SelectedItem ?? RightTreeContainer.SelectedItem;

                if (e.Key == Key.Down && tree.ItemCount > 0)
                {
                    tree.IsKeyboardUsed = true;
                    tree.SelectedIndex = 0;
                    tree.Focus(NavigationMethod.Directional);
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    var page = this.FindAncestorOfType<LauncherPage>();
                    if (page is { DataContext: ViewModels.LauncherPage ctx } && ctx.Popup == null)
                        OnClearSearchFilter(this, e);
                }
                else if (e.Key == Key.Enter)
                {
                    if (selected is ViewModels.RepositoryNode { IsRepository: true } node)
                    {
                        node.Open();
                        e.Handled = true;
                    }
                    else if (selected == null && ViewModels.Welcome.Instance.CloneURL != null)
                    {
                        ViewModels.Welcome.Instance.CloneFromSearch();
                        e.Handled = true;
                    }
                }
                else if (e.Key == Key.Delete || e.Key == Key.Back)
                {
                    if (selected is ViewModels.RepositoryNode node)
                    {
                        node.Delete();
                        e.Handled = true;
                    }
                }
            }
        }

        private void OnSearchHotKey(object sender, RoutedEventArgs e)
        {
            SearchBox.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }

        private void OnClearSearchFilter(object sender, RoutedEventArgs e)
        {
            ViewModels.Welcome.Instance.ClearSearchFilter();
            SearchBox.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }

        private void OnTreeNodeContextRequested(object sender, ContextRequestedEventArgs ev)
        {
            if (sender is Grid { DataContext: ViewModels.RepositoryNode node } grid)
            {
                var menu = new ContextMenu();

                var refreshStatus = new MenuItem();
                refreshStatus.Header = App.Text("Welcome.RefreshStatus");
                refreshStatus.Icon = this.CreateMenuIcon("Icons.Loading");
                refreshStatus.Click += async (_, e) =>
                {
                    ViewModels.RepositorySizes.Refresh(node);
                    ViewModels.RepositoryVisibilities.Refresh(node);
                    await node.UpdateStatusAsync(true, null);
                    e.Handled = true;
                };

                var edit = new MenuItem();
                edit.Header = App.Text("Welcome.Edit");
                edit.Icon = this.CreateMenuIcon("Icons.Edit");
                edit.Click += (_, e) =>
                {
                    node.Edit();
                    e.Handled = true;
                };

                var move = new MenuItem();
                move.Header = App.Text("Welcome.Move");
                move.Icon = this.CreateMenuIcon("Icons.MoveTo");
                move.Click += (_, e) =>
                {
                    node.Move();
                    e.Handled = true;
                };

                var delete = new MenuItem();
                delete.Header = App.Text("Welcome.Delete");
                delete.Icon = this.CreateMenuIcon("Icons.Clear");
                delete.Click += (_, e) =>
                {
                    node.Delete();
                    e.Handled = true;
                };

                if (!node.IsRepository)
                {
                    if (node.SubNodes.Count > 0)
                    {
                        var openAll = new MenuItem();
                        openAll.Header = App.Text("Welcome.OpenAllInNode");
                        openAll.Icon = this.CreateMenuIcon("Icons.Folder.Open");
                        openAll.Click += (_, e) =>
                        {
                            node.Open();
                            e.Handled = true;
                        };

                        menu.Items.Add(openAll);
                        menu.Items.Add(refreshStatus);
                        menu.Items.Add(new MenuItem() { Header = "-" });
                    }

                    var addSubFolder = new MenuItem();
                    addSubFolder.Header = App.Text("Welcome.AddSubFolder");
                    addSubFolder.Icon = this.CreateMenuIcon("Icons.Folder.Add");
                    addSubFolder.Click += (_, e) =>
                    {
                        node.AddSubFolder();
                        e.Handled = true;
                    };

                    var isParentUntracked = ViewModels.Welcome.Instance.IsInUntrackedGroup(node);
                    var track = new MenuItem();
                    track.Header = App.Text("Welcome.TrackChanges");
                    track.IsEnabled = !isParentUntracked;
                    if (node.TrackChanges && !isParentUntracked)
                        track.Icon = this.CreateMenuIcon("Icons.Check");
                    track.Click += (_, e) =>
                    {
                        ViewModels.Welcome.Instance.ToggleTrackChanges(node);
                        e.Handled = true;
                    };

                    menu.Items.Add(addSubFolder);
                    menu.Items.Add(edit);
                    menu.Items.Add(move);
                    menu.Items.Add(track);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(delete);
                }
                else if (Directory.Exists(node.Id))
                {
                    var open = new MenuItem();
                    open.Header = App.Text("Welcome.OpenOrInit");
                    open.Icon = this.CreateMenuIcon("Icons.Folder.Open");
                    open.Click += (_, e) =>
                    {
                        node.Open();
                        e.Handled = true;
                    };

                    var explore = new MenuItem();
                    explore.Header = App.Text("Repository.Explore");
                    explore.Icon = this.CreateMenuIcon("Icons.Explore");
                    explore.Click += (_, e) =>
                    {
                        node.OpenInFileManager();
                        e.Handled = true;
                    };

                    var terminal = new MenuItem();
                    terminal.Header = App.Text("Repository.Terminal");
                    terminal.Icon = this.CreateMenuIcon("Icons.Terminal");
                    terminal.Click += (_, e) =>
                    {
                        node.OpenTerminal();
                        e.Handled = true;
                    };

                    menu.Items.Add(open);
                    menu.Items.Add(refreshStatus);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(explore);
                    menu.Items.Add(terminal);

                    if (node.TryGetVisitURL(out var visitURL))
                    {
                        var isGitHub = Models.Remote.IsGitHubPage(visitURL);
                        var visit = new MenuItem();
                        visit.Header = App.Text(isGitHub ? "Repository.VisitGitHub" : "RemoteCM.OpenInBrowser");
                        visit.Icon = this.CreateMenuIcon(isGitHub ? "Icons.GitHub" : "Icons.Remotes");
                        visit.Click += (_, e) =>
                        {
                            Native.OS.OpenBrowser(visitURL);
                            e.Handled = true;
                        };

                        menu.Items.Add(visit);
                    }

                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(edit);
                    menu.Items.Add(move);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(delete);
                }
                else
                {
                    menu.Items.Add(delete);
                }

                menu.Open(grid);
            }

            ev.Handled = true;
        }

        private void OnLocalChangesTipOpening(object sender, CancelRoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.RepositoryNode node } control)
                ToolTip.SetTip(control, ViewModels.LocalChangesTip.Build(node));
        }

        private void OnSizeTipOpening(object sender, CancelRoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.RepositoryNode node } control)
                ToolTip.SetTip(control, ViewModels.RepositorySizes.BuildTip(node));
        }

        private void OnVisibilityTipOpening(object sender, CancelRoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.RepositoryNode node } control)
                ToolTip.SetTip(control, ViewModels.RepositoryVisibilities.BuildTip(node));
        }

        private void OnAheadTipOpening(object sender, CancelRoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.RepositoryNode node } control)
                ToolTip.SetTip(control, ViewModels.LocalChangesTip.BuildAhead(node));
        }

        private void OnBehindTipOpening(object sender, CancelRoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.RepositoryNode node } control)
                ToolTip.SetTip(control, ViewModels.LocalChangesTip.BuildBehind(node));
        }

        private void OnPointerPressedTreeNode(object sender, PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(sender as Visual).Properties.IsLeftButtonPressed)
            {
                _pressTreeNodeEvent = e;
                _startDragTreeNode = false;
            }
            else
            {
                _pressTreeNodeEvent = null;
                _startDragTreeNode = false;
            }
        }

        private void OnPointerReleasedOnTreeNode(object _1, PointerReleasedEventArgs _2)
        {
            _pressTreeNodeEvent = null;
            _startDragTreeNode = false;
        }

        private async void OnPointerMovedOverTreeNode(object sender, PointerEventArgs e)
        {
            if (_pressTreeNodeEvent != null &&
                !_startDragTreeNode &&
                sender is Grid { DataContext: ViewModels.RepositoryNode node } grid)
            {
                var delta = e.GetPosition(grid) - _pressTreeNodeEvent.GetPosition(grid);
                var sizeSquired = delta.X * delta.X + delta.Y * delta.Y;
                if (sizeSquired < 64)
                    return;

                _startDragTreeNode = true;

                var data = new DataTransfer();
                data.Add(DataTransferItem.Create(_dndRepoNode, node.Id));
                await DragDrop.DoDragDropAsync(_pressTreeNodeEvent, data, DragDropEffects.Move);
            }
        }

        // Only one node can be selected in both columns.
        private void OnTreeViewSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count > 0)
                (sender == TreeContainer ? RightTreeContainer : TreeContainer).SelectedItem = null;
        }

        // Returns -1 when there is only one column, so moving nodes keeps their saved columns.
        private int GetColumn(object sender)
        {
            if (!ViewModels.Welcome.Instance.IsTwoColumns)
                return -1;

            return (sender as Visual)?.FindAncestorOfType<RepositoryListBox>(true) == RightTreeContainer ? 1 : 0;
        }

        private void OnTreeViewLostFocus(object _1, RoutedEventArgs _2)
        {
            _pressTreeNodeEvent = null;
            _startDragTreeNode = false;
        }

        private void DragOverTreeView(object sender, DragEventArgs e)
        {
            if (e.DataTransfer.Contains(DataFormat.File) || e.DataTransfer.Contains(_dndRepoNode))
            {
                e.DragEffects = DragDropEffects.Move;
                e.Handled = true;
            }
            else
            {
                e.DragEffects = DragDropEffects.None;
                e.Handled = true;
            }
        }

        private async void DropOnTreeView(object sender, DragEventArgs e)
        {
            if (e.DataTransfer.TryGetValue(_dndRepoNode) is { Length: > 1 } nodeId)
            {
                var moved = ViewModels.Welcome.Instance.FindNodeById(nodeId);
                ViewModels.Welcome.Instance.MoveNode(moved, null, GetColumn(sender));
                e.Handled = true;
            }
            else if (e.DataTransfer.Contains(DataFormat.File))
            {
                e.Handled = true;

                var column = GetColumn(sender);
                var items = e.DataTransfer.TryGetFiles() ?? [];
                var refresh = false;

                foreach (var item in items)
                {
                    var root = item.Path.LocalPath;
                    if (!Directory.Exists(root))
                    {
                        if (File.Exists(root))
                            root = Path.GetDirectoryName(root);
                        else
                            continue;
                    }

                    var rs = await ViewModels.Welcome.Instance.GetRepositoryRootAsync(root);
                    if (!rs.IsSuccess)
                    {
                        if (Models.SafeDirectories.IsUntrustedRepository(rs.StdErr) &&
                            Models.SafeDirectories.TryGetSafeDirectoryValue(root, rs.StdErr, out var safeDirectory))
                        {
                            var pageView = this.FindAncestorOfType<LauncherPage>();
                            if (pageView is { DataContext: ViewModels.LauncherPage page })
                            {
                                page.Popup = new ViewModels.TrustRepository(page.Node.Id, root, rs.StdErr, safeDirectory, null, false, false, 0);
                                break; // Stop processing further because `SourceGit` only supports processing one popup at a time.
                            }
                        }
                    }
                    else
                    {
                        await ViewModels.Welcome.Instance.AddRepositoryAsync(rs.StdOut.Trim(), null, true, false, column);
                        refresh = true;
                    }
                }

                if (refresh)
                    ViewModels.Welcome.Instance.Refresh();
            }

            _pressTreeNodeEvent = null;
            _startDragTreeNode = false;
        }

        private void DragOverTreeNode(object sender, DragEventArgs e)
        {
            if (e.DataTransfer.Contains(DataFormat.File) || e.DataTransfer.Contains(_dndRepoNode))
            {
                if (sender is not Grid { DataContext: ViewModels.RepositoryNode })
                    return;

                e.DragEffects = DragDropEffects.Move;
                e.Handled = true;
            }
        }

        private async void DropOnTreeNode(object sender, DragEventArgs e)
        {
            if (sender is not Grid grid)
                return;

            if (grid.DataContext is not ViewModels.RepositoryNode to)
            {
                e.Handled = true;
                return;
            }

            if (to.IsRepository)
                to = ViewModels.Welcome.Instance.FindParentGroup(to);

            // Rows can be recreated while adding repositories.
            var column = GetColumn(sender);

            if (e.DataTransfer.TryGetValue(_dndRepoNode) is { } nodeId)
            {
                e.Handled = true;

                var moved = ViewModels.Welcome.Instance.FindNodeById(nodeId);
                if (to != moved)
                    ViewModels.Welcome.Instance.MoveNode(moved, to, column);
            }
            else if (e.DataTransfer.Contains(DataFormat.File))
            {
                e.Handled = true;

                var items = e.DataTransfer.TryGetFiles() ?? [];
                var refresh = false;

                foreach (var item in items)
                {
                    var root = item.Path.LocalPath;
                    if (!Directory.Exists(root))
                    {
                        if (File.Exists(root))
                            root = Path.GetDirectoryName(root);
                        else
                            continue;
                    }

                    var rs = await ViewModels.Welcome.Instance.GetRepositoryRootAsync(root);
                    if (!rs.IsSuccess)
                    {
                        if (Models.SafeDirectories.IsUntrustedRepository(rs.StdErr) &&
                            Models.SafeDirectories.TryGetSafeDirectoryValue(root, rs.StdErr, out var safeDirectory))
                        {
                            var pageView = this.FindAncestorOfType<LauncherPage>();
                            if (pageView is { DataContext: ViewModels.LauncherPage page })
                            {
                                page.Popup = new ViewModels.TrustRepository(page.Node.Id, root, rs.StdErr, safeDirectory, to, false, false, 0);
                                break; // Stop processing further because `SourceGit` only supports processing one popup at a time.
                            }
                        }
                    }
                    else
                    {
                        await ViewModels.Welcome.Instance.AddRepositoryAsync(rs.StdOut.Trim(), to, true, false, column);
                        refresh = true;
                    }
                }

                if (refresh)
                    ViewModels.Welcome.Instance.Refresh();
            }

            _pressTreeNodeEvent = null;
            _startDragTreeNode = false;
        }

        private void OnTappedTreeNode(object sender, TappedEventArgs e)
        {
            // The arrow handles clicks by itself.
            if ((e.Source as Visual)?.FindAncestorOfType<RepositoryTreeNodeToggleButton>(true) != null)
                return;

            if (sender is Grid { DataContext: ViewModels.RepositoryNode { IsRepository: false } node })
            {
                ViewModels.Welcome.Instance.ToggleNodeIsExpanded(node);
                e.Handled = true;
            }
        }

        private void OnDoubleTappedTreeNode(object sender, TappedEventArgs e)
        {
            if (sender is Grid { DataContext: ViewModels.RepositoryNode node })
            {
                // Groups are already toggled by the first click.
                if (node.IsRepository)
                    node.Open();

                e.Handled = true;
            }
        }

        private PointerPressedEventArgs _pressTreeNodeEvent = null;
        private bool _startDragTreeNode = false;
        private readonly DataFormat<string> _dndRepoNode = DataFormat.CreateStringApplicationFormat("sourcegit-dnd-repo-node");
    }
}
