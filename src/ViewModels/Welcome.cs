using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;

using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class Welcome : ObservableObject
    {
        public static Welcome Instance { get; } = new();

        public AvaloniaList<RepositoryNode> Rows
        {
            get;
            private set;
        } = [];

        // Only used when `IsTwoColumns` is true.
        public AvaloniaList<RepositoryNode> RightRows
        {
            get;
        } = [];

        public bool IsTwoColumns => Preferences.Instance.UseTwoColumnsOnWelcome;

        public string SearchFilter
        {
            get => _searchFilter;
            set
            {
                if (SetProperty(ref _searchFilter, value))
                {
                    CloneURL = Models.RepositoryURL.Parse(value);
                    Refresh();
                }
            }
        }

        // Address of a remote repository entered into the search box. Null if it is just a text.
        public string CloneURL
        {
            get => _cloneURL;
            private set => SetProperty(ref _cloneURL, value);
        }

        public CancellationToken StatusCheckCancellationToken => _statusCheckCancellation.Token;

        public Welcome()
        {
            Refresh();
            Preferences.Instance.PropertyChanged += OnPreferencesPropertyChanged;
        }

        public void Refresh()
        {
            if (string.IsNullOrWhiteSpace(_searchFilter))
            {
                foreach (var node in Preferences.Instance.RepositoryNodes)
                    ResetVisibility(node);
            }
            else
            {
                foreach (var node in Preferences.Instance.RepositoryNodes)
                    SetVisibilityBySearch(node);
            }

            var nodes = Preferences.Instance.RepositoryNodes;
            var rows = new List<RepositoryNode>();
            var rightRows = new List<RepositoryNode>();
            if (IsTwoColumns)
            {
                MakeTreeRows(rows, nodes.FindAll(x => x.Column != 1));
                MakeTreeRows(rightRows, nodes.FindAll(x => x.Column == 1));
            }
            else
            {
                MakeTreeRows(rows, nodes);
            }

            Rows.Clear();
            Rows.AddRange(rows);
            RightRows.Clear();
            RightRows.AddRange(rightRows);
            RefreshHasLocalChanges();

            // There may be new repositories in the list.
            if (App.GetLauncher()?.ActivePage is { Data: Welcome })
            {
                _ = RepositorySizes.UpdateAsync();
                _ = RepositoryVisibilities.UpdateAsync();
            }
        }

        public void RefreshHasLocalChanges()
        {
            foreach (var node in Preferences.Instance.RepositoryNodes)
                node.RefreshHasLocalChanges();
        }

        public async Task UpdateStatusAsync(bool force, CancellationToken? token)
        {
            if (_isUpdatingStatus)
                return;

            _isUpdatingStatus = true;

            try
            {
                // avoid collection was modified while enumerating.
                var nodes = new List<RepositoryNode>();
                nodes.AddRange(Preferences.Instance.RepositoryNodes);

                foreach (var node in nodes)
                    await node.UpdateStatusAsync(force, token);
            }
            finally
            {
                _isUpdatingStatus = false;
            }
        }

        private async void OnPreferencesPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Preferences.UseTwoColumnsOnWelcome))
            {
                OnPropertyChanged(nameof(IsTwoColumns));
                Refresh();
                return;
            }

            if (e.PropertyName == nameof(Preferences.ShowRepositorySizes))
            {
                if (Preferences.Instance.ShowRepositorySizes)
                    RepositorySizes.RefreshAll();
                else
                    RepositorySizes.Cancel();
                return;
            }

            if (e.PropertyName != nameof(Preferences.CheckRepositoryStatusOnWelcome))
                return;

            if (Preferences.Instance.CheckRepositoryStatusOnWelcome)
            {
                while (_isUpdatingStatus)
                    await Task.Delay(50);

                if (!Preferences.Instance.CheckRepositoryStatusOnWelcome)
                    return;

                await UpdateStatusAsync(false, _statusCheckCancellation.Token);
            }
            else
            {
                _statusCheckCancellation.Cancel();
                _statusCheckCancellation = new CancellationTokenSource();
            }
        }

        public void ToggleTrackChanges(RepositoryNode group)
        {
            group.TrackChanges = !group.TrackChanges;
            Preferences.Instance.Save();
            RefreshHasLocalChanges();
        }

        // Changes inside of a group are not tracked if any of its parents is not tracked.
        public bool IsInUntrackedGroup(RepositoryNode node)
        {
            for (var parent = FindParentGroup(node); parent != null; parent = FindParentGroup(parent))
            {
                if (!parent.TrackChanges)
                    return true;
            }

            return false;
        }

        public void ToggleNodeIsExpanded(RepositoryNode node)
        {
            node.IsExpanded = !node.IsExpanded;

            var depth = node.Depth;
            var rows = Rows.Contains(node) ? Rows : RightRows;
            var idx = rows.IndexOf(node);
            if (idx == -1)
                return;

            if (node.IsExpanded)
            {
                var subrows = new List<RepositoryNode>();
                MakeTreeRows(subrows, node.SubNodes, depth + 1);
                rows.InsertRange(idx + 1, subrows);
            }
            else
            {
                var removeCount = 0;
                for (int i = idx + 1; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row.Depth <= depth)
                        break;

                    removeCount++;
                }
                rows.RemoveRange(idx + 1, removeCount);
            }
        }

        public async Task<Commands.Command.Result> GetRepositoryRootAsync(string path)
        {
            if (!Preferences.Instance.IsGitConfigured())
                return Commands.Command.Result.Failed(App.Text("NotConfigured"));

            var isBare = await new Commands.IsBareRepository(path).GetResultAsync();
            if (isBare)
                return new Commands.Command.Result { IsSuccess = true, StdOut = path };

            return await new Commands.QueryRepositoryRootPath(path).GetResultAsync();
        }

        public async Task AddRepositoryAsync(string path, RepositoryNode parent, bool moveNode, bool open, int column = -1)
        {
            var node = Preferences.Instance.FindOrAddNodeByRepositoryPath(path, parent, moveNode);
            if (parent == null && column >= 0 && node.Column != column)
            {
                node.Column = column;
                Preferences.Instance.Save();
            }

            await node.UpdateStatusAsync(false, null);

            if (open)
                node.Open();
        }

        public void Clone()
        {
            if (!Preferences.Instance.IsGitConfigured())
            {
                Models.Notification.Send(null, App.Text("NotConfigured"), true);
                return;
            }

            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new Clone(activePage.Node.Id);
        }

        public void CloneFromSearch()
        {
            if (string.IsNullOrEmpty(_cloneURL))
                return;

            if (!Preferences.Instance.IsGitConfigured())
            {
                Models.Notification.Send(null, App.Text("NotConfigured"), true);
                return;
            }

            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new Clone(activePage.Node.Id) { Remote = _cloneURL };
        }

        public void OpenLocalRepository()
        {
            if (!Preferences.Instance.IsGitConfigured())
            {
                Models.Notification.Send(null, App.Text("NotConfigured"), true);
                return;
            }

            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new OpenLocalRepository(activePage.Node.Id, null);
        }

        public void CreateRepository()
        {
            if (!Preferences.Instance.IsGitConfigured())
            {
                Models.Notification.Send(null, App.Text("NotConfigured"), true);
                return;
            }

            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new CreateRepository(activePage.Node.Id);
        }

        public void OpenTerminal()
        {
            if (!Preferences.Instance.IsGitConfigured())
                Models.Notification.Send(null, App.Text("NotConfigured"), true);
            else
                Native.OS.OpenTerminal(null);
        }

        public void ScanDefaultCloneDir()
        {
            if (!Preferences.Instance.IsGitConfigured())
            {
                Models.Notification.Send(null, App.Text("NotConfigured"), true);
                return;
            }

            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new ScanRepositories();
        }

        public void ClearSearchFilter()
        {
            SearchFilter = string.Empty;
        }

        public void AddRootNode()
        {
            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new CreateGroup(null);
        }

        public void AddRootNodeToRight()
        {
            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new CreateGroup(null, 1);
        }

        public RepositoryNode FindNodeById(string id, RepositoryNode root = null)
        {
            var collection = (root == null) ? Preferences.Instance.RepositoryNodes : root.SubNodes;
            foreach (var node in collection)
            {
                if (node.Id.Equals(id, StringComparison.Ordinal))
                    return node;

                var sub = FindNodeById(id, node);
                if (sub != null)
                    return sub;
            }

            return null;
        }

        public RepositoryNode FindParentGroup(RepositoryNode node, RepositoryNode group = null)
        {
            var collection = (group == null) ? Preferences.Instance.RepositoryNodes : group.SubNodes;
            if (collection.Contains(node))
                return group;

            foreach (var item in collection)
            {
                if (!item.IsRepository)
                {
                    var parent = FindParentGroup(node, item);
                    if (parent != null)
                        return parent;
                }
            }

            return null;
        }

        // Negative `column` means that the column should not be changed.
        public void MoveNode(RepositoryNode from, RepositoryNode to, int column = -1)
        {
            // A group can not be moved into its own sub-group.
            if (from == null || (to != null && FindNodeById(to.Id, from) != null))
                return;

            Preferences.Instance.MoveNode(from, to, false);
            if (to == null && column >= 0)
                from.Column = column;

            Preferences.Instance.Save();
            Refresh();
        }

        private void ResetVisibility(RepositoryNode node)
        {
            node.IsVisible = true;
            foreach (var subNode in node.SubNodes)
                ResetVisibility(subNode);
        }

        private void SetVisibilityBySearch(RepositoryNode node)
        {
            if (!node.IsRepository)
            {
                if (node.Name.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase))
                {
                    node.IsVisible = true;
                    foreach (var subNode in node.SubNodes)
                        ResetVisibility(subNode);
                }
                else
                {
                    bool hasVisibleSubNode = false;
                    foreach (var subNode in node.SubNodes)
                    {
                        SetVisibilityBySearch(subNode);
                        hasVisibleSubNode |= subNode.IsVisible;
                    }
                    node.IsVisible = hasVisibleSubNode;
                }
            }
            else
            {
                node.IsVisible = node.Name.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) ||
                    node.Id.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) ||
                    (_cloneURL != null && Models.RepositoryURL.IsSame(node.RemoteURL, _cloneURL));
            }
        }

        private void MakeTreeRows(List<RepositoryNode> rows, List<RepositoryNode> nodes, int depth = 0)
        {
            foreach (var node in nodes)
            {
                if (!node.IsVisible)
                    continue;

                node.Depth = depth;
                node.HasSubNodes = node.SubNodes.Count > 0;
                rows.Add(node);

                if (node.IsRepository || !node.IsExpanded)
                    continue;

                MakeTreeRows(rows, node.SubNodes, depth + 1);
            }
        }

        private string _searchFilter = string.Empty;
        private string _cloneURL = null;
        private bool _isUpdatingStatus = false;
        private CancellationTokenSource _statusCheckCancellation = new();
    }
}
