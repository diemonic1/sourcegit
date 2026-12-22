using System;
using System.Collections.Generic;

namespace SourceGit.Models
{
    /// <summary>
    ///     Finds commits made by accounts of the user, and lines of the graph with such commits.
    /// </summary>
    public class OwnCommits
    {
        public OwnCommits(IEnumerable<GitHubAccount> accounts)
        {
            foreach (var account in accounts)
            {
                Add(_emails, account.AuthorEmail);
                Add(_names, account.AuthorName);
                Add(_names, account.Login);
                Add(_logins, account.Login);
            }
        }

        public bool Contains(Commit commit)
        {
            var author = commit.Author;
            if (_emails.Contains(author.Email) || _names.Contains(author.Name))
                return true;

            // `LOGIN@users.noreply.github.com` or `ID+LOGIN@users.noreply.github.com`
            if (!author.Email.EndsWith(NOREPLY, StringComparison.OrdinalIgnoreCase))
                return false;

            var login = author.Email.Substring(0, author.Email.Length - NOREPLY.Length);
            return _logins.Contains(login.Substring(login.IndexOf('+') + 1));
        }

        /// <summary>
        ///     Keeps colors only for lines with own commits. The graph must be generated from the same commits.
        /// </summary>
        public void Highlight(CommitGraph graph, List<Commit> commits)
        {
            var paths = new HashSet<CommitGraph.Path>();
            for (var i = 0; i < commits.Count; i++)
            {
                if (graph.Dots[i].Path is { } path && Contains(commits[i]))
                    paths.Add(path);
            }

            foreach (var path in graph.Paths)
                path.IsHighlighted = paths.Contains(path);

            foreach (var link in graph.Links)
                link.IsHighlighted = paths.Contains(link.Path);

            for (var i = 0; i < commits.Count; i++)
            {
                var dot = graph.Dots[i];
                dot.IsHighlighted = dot.Path != null ? paths.Contains(dot.Path) : Contains(commits[i]);
                commits[i].IsHighlightedInGraph = dot.IsHighlighted;
                commits[i].IsMutedInGraph = !dot.IsHighlighted;
            }
        }

        private static void Add(HashSet<string> target, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                target.Add(value.Trim());
        }

        private const string NOREPLY = "@users.noreply.github.com";

        private readonly HashSet<string> _emails = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _logins = new(StringComparer.OrdinalIgnoreCase);
    }
}
