using System;
using System.Collections.Generic;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Tooltips of marks on the welcome page: dots of uncommitted changes and commits to push, the number of commits to pull.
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
                Collect(repos, node, x => x.HasLocalChanges);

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

        public static string BuildBehind(RepositoryNode node)
        {
            return BuildCommits(node, App.Text("Welcome.Behind", node.Behind), x => x.Behind, '↓');
        }

        public static string BuildAhead(RepositoryNode node)
        {
            return BuildCommits(node, App.Text("Welcome.Ahead", node.Ahead), x => x.Ahead, '↑');
        }

        private static string BuildCommits(RepositoryNode node, string title, Func<RepositoryNode, int> count, char arrow)
        {
            if (node.IsRepository)
                return title;

            var lines = new List<string>() { title };
            var repos = new List<RepositoryNode>();
            Collect(repos, node, x => count(x) > 0);

            for (var i = 0; i < repos.Count && i < MaxRepositories; i++)
                lines.Add($"• {repos[i].Name} ({count(repos[i])}{arrow})");

            if (repos.Count > MaxRepositories)
                lines.Add(App.Text("Welcome.LocalChanges.More", repos.Count - MaxRepositories));

            return string.Join('\n', lines);
        }

        private static void Collect(List<RepositoryNode> outs, RepositoryNode group, Predicate<RepositoryNode> match)
        {
            foreach (var node in group.SubNodes)
            {
                if (!node.IsRepository)
                    Collect(outs, node, match);
                else if (match(node))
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
