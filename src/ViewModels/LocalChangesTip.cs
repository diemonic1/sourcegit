using System.Collections.Generic;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Tooltip of the dot that marks uncommitted changes on the welcome page.
    /// </summary>
    public static class LocalChangesTip
    {
        public static string Build(RepositoryNode node)
        {
            var lines = new List<string>() { App.Text("Welcome.LocalChanges") };

            if (node.IsRepository)
            {
                lines.AddRange(Describe(node.Status));
            }
            else
            {
                var repos = new List<RepositoryNode>();
                CollectChanged(repos, node);

                for (var i = 0; i < repos.Count && i < MaxRepositories; i++)
                {
                    var details = string.Join(", ", Describe(repos[i].Status));
                    lines.Add(details.Length > 0 ? $"• {repos[i].Name} ({details})" : $"• {repos[i].Name}");
                }

                if (repos.Count > MaxRepositories)
                    lines.Add(App.Text("Welcome.LocalChanges.More", repos.Count - MaxRepositories));
            }

            return string.Join('\n', lines);
        }

        private static void CollectChanged(List<RepositoryNode> outs, RepositoryNode group)
        {
            foreach (var node in group.SubNodes)
            {
                if (!node.IsRepository)
                    CollectChanged(outs, node);
                else if (node.Status is { HasLocalChanges: true })
                    outs.Add(node);
            }
        }

        private static List<string> Describe(Models.RepositoryStatus status)
        {
            var parts = new List<string>();
            if (status == null)
                return parts;

            if (status.Conflicts > 0)
                parts.Add(App.Text("Welcome.LocalChanges.Conflicts", status.Conflicts));
            if (status.Staged > 0)
                parts.Add(App.Text("Welcome.LocalChanges.Staged", status.Staged));
            if (status.Unstaged > 0)
                parts.Add(App.Text("Welcome.LocalChanges.Unstaged", status.Unstaged));
            if (status.Untracked > 0)
                parts.Add(App.Text("Welcome.LocalChanges.Untracked", status.Untracked));
            return parts;
        }

        private const int MaxRepositories = 25;
    }
}
