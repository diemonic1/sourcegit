using System;
using System.IO;

namespace SourceGit.ViewModels
{
    // Tabs of repositories that were moved or deleted.
    public partial class Launcher
    {
        public LauncherPage FindPage(MissingRepository missing)
        {
            foreach (var page in Pages)
            {
                if (page.Data == missing)
                    return page;
            }

            return null;
        }

        /// <summary>
        ///     Replaces the opened repository after its folder disappeared.
        /// </summary>
        public void ShowMissingRepository(LauncherPage page)
        {
            if (page.Data is not Repository repo)
                return;

            var message = repo.GetCommitMessage();
            repo.Close();

            page.Popup?.Cleanup();
            page.Popup = null;
            page.Data = new MissingRepository(page.Node, message);
            page.ChangeDirtyState(Models.DirtyState.HasLocalChanges, true);
            page.ChangeDirtyState(Models.DirtyState.HasPendingPullOrPush, true);

            if (page == _activePage)
                CommandPalette = null;
        }

        /// <summary>
        ///     Opens the repository in its tab again, if its folder is available.
        /// </summary>
        public void RestoreRepository(LauncherPage page)
        {
            if (page.Data is not MissingRepository missing || !Models.RepositoryLocation.Exists(page.Node.Id))
                return;

            var isBare = new Commands.IsBareRepository(page.Node.Id).GetResult();
            var gitDir = isBare ? page.Node.Id : GetRepositoryGitDir(page.Node.Id);
            if (string.IsNullOrEmpty(gitDir))
                return;

            page.Node.IsInvalid = false;

            var repo = new Repository(isBare, page.Node.Id, gitDir);
            repo.Open();
            if (!string.IsNullOrEmpty(missing.CommitMessage))
                repo.SetCommitMessage(missing.CommitMessage);

            // For example, a popup to clone it again. A running one is kept.
            page.CancelPopup();
            page.Notifications.Clear();
            page.Data = repo;
        }

        /// <summary>
        ///     Changes the folder of a lost repository. Its name, icon and group are kept.
        /// </summary>
        public void RelocateRepository(RepositoryNode node, string path)
        {
            var from = node.Id;
            var to = path.Replace('\\', '/').TrimEnd('/');
            if (to.Equals(from, StringComparison.Ordinal))
                return;

            LauncherPage lost = null;
            LauncherPage opened = null;
            foreach (var page in Pages)
            {
                if (page.Node == node)
                    lost = page;
                else if (page.Node.Id.Equals(to, StringComparison.Ordinal))
                    opened = page;
            }

            var pref = Preferences.Instance;
            var known = pref.FindNode(to);
            if (known != null && known != node)
            {
                // The new folder is already in the list, so the lost one is not needed any more.
                if (!node.IsUnmanaged)
                {
                    pref.RemoveNode(node, false);
                    Models.RepositoryIcon.Delete(node.Icon);
                }

                if (lost != null)
                    lost.Node = known;
            }
            else
            {
                if (node.Name.Equals(Path.GetFileName(from), StringComparison.Ordinal))
                    node.Name = Path.GetFileName(to);

                node.Id = to;
                node.IsInvalid = false;
                node.ConfigTime = default;

                if (opened != null)
                    opened.Node = node;
            }

            foreach (var workspace in pref.Workspaces)
            {
                var repos = workspace.Repositories;
                var idx = repos.IndexOf(from);
                if (idx < 0)
                    continue;

                if (repos.Contains(to))
                    repos.RemoveAt(idx);
                else
                    repos[idx] = to;
            }

            if (lost != null && opened != null)
            {
                ActivePage = opened;
                lost.Popup = null;
                lost.Data = null;
                Pages.Remove(lost);
            }

            UpdateWorkspaceRepositories();
            pref.SortByRenamedNode(node);
            Welcome.Instance.Refresh();
        }

        /// <summary>
        ///     Shows the list of repositories instead of the lost one.
        /// </summary>
        public void ShowWelcomeInTab(LauncherPage page)
        {
            page.Notifications.Clear();
            page.Node = new RepositoryNode() { Id = Guid.NewGuid().ToString() };
            page.Data = Welcome.Instance;
            UpdateWorkspaceRepositories();
        }

        /// <summary>
        ///     Tabs of lost repositories are useless after removing them from the list.
        /// </summary>
        public void CloseRemovedMissingRepositories()
        {
            foreach (var page in Pages)
            {
                if (page.Data is MissingRepository { Node: { IsUnmanaged: false } node } && Preferences.Instance.FindNode(node.Id) == null)
                    ShowWelcomeInTab(page);
            }
        }

        private void UpdateWorkspaceRepositories()
        {
            _activeWorkspace.Repositories.Clear();
            foreach (var page in Pages)
            {
                if (page.Node.IsRepository)
                    _activeWorkspace.Repositories.Add(page.Node.Id);
            }

            if (_activePage is { Node.IsRepository: true })
                _activeWorkspace.ActiveIdx = _activeWorkspace.Repositories.IndexOf(_activePage.Node.Id);
        }
    }
}
