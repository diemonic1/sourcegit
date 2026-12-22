using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class DeleteRepositoryNode : Popup
    {
        public RepositoryNode Node
        {
            get;
        }

        public DeleteRepositoryNode(RepositoryNode node)
        {
            Node = node;
        }

        public override Task<bool> Sure()
        {
            Preferences.Instance.RemoveNode(Node, true);
            DeleteIcons(Node);
            Welcome.Instance.Refresh();
            App.GetLauncher().CloseRemovedMissingRepositories();
            return Task.FromResult(true);
        }

        private static void DeleteIcons(RepositoryNode node)
        {
            Models.RepositoryIcon.Delete(node.Icon);
            foreach (var sub in node.SubNodes)
                DeleteIcons(sub);
        }
    }
}
