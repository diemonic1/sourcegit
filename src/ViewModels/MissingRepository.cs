using System.IO;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Content of a tab whose repository was moved or deleted.
    /// </summary>
    public class MissingRepository
    {
        public RepositoryNode Node { get; }

        // Path as it is shown by the file manager.
        public string LastPath { get; }

        // Message that was typed before the repository was lost.
        public string CommitMessage { get; }

        public MissingRepository(RepositoryNode node, string commitMessage = null)
        {
            Node = node;
            LastPath = node.Id.Replace('/', Path.DirectorySeparatorChar);
            CommitMessage = commitMessage;
        }

        public async Task LocateAsync(string folder)
        {
            var root = await Welcome.Instance.GetRepositoryRootAsync(folder);
            if (!root.IsSuccess || string.IsNullOrWhiteSpace(root.StdOut))
            {
                var message = App.Text("MissingRepository.NotRepository", folder);
                Models.Notification.Send(Node.Id, $"{message}\n\n{root.StdErr}".Trim(), true);
                return;
            }

            // It may come back or be closed while the folder was being selected.
            var launcher = App.GetLauncher();
            if (launcher.FindPage(this) == null)
                return;

            launcher.RelocateRepository(Node, root.StdOut.Trim());
            launcher.OpenRepositoryInTab(Preferences.Instance.FindNode(root.StdOut.Trim().Replace('\\', '/').TrimEnd('/')) ?? Node, null);
        }

        public void CloneAgain()
        {
            if (!Preferences.Instance.IsGitConfigured())
            {
                Models.Notification.Send(Node.Id, App.Text("NotConfigured"), true);
                return;
            }

            var page = App.GetLauncher().FindPage(this);
            if (page != null && page.CanCreatePopup())
                page.Popup = new Clone(Node.Id, Node);
        }

        public void Remove()
        {
            var launcher = App.GetLauncher();
            var page = launcher.FindPage(this);
            if (page == null || !page.CanCreatePopup())
                return;

            // Submodules and worktrees are not in the list.
            if (Node.IsUnmanaged)
                launcher.ShowWelcomeInTab(page);
            else
                page.Popup = new DeleteRepositoryNode(Node);
        }
    }
}
