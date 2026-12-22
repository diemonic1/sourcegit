using System;
using System.Collections.Generic;

namespace SourceGit.Models
{
    /// <summary>
    ///     Finds commits made by accounts of the user or by one selected person.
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

        public OwnCommits(User user, bool isCommitter)
        {
            Add(_emails, user.Email);
            Add(_names, user.Name);
            _isCommitter = isCommitter;
        }

        public bool Contains(Commit commit)
        {
            var author = _isCommitter ? commit.Committer : commit.Author;
            if (_emails.Contains(author.Email) || _names.Contains(author.Name))
                return true;

            // `LOGIN@users.noreply.github.com` or `ID+LOGIN@users.noreply.github.com`
            if (!author.Email.EndsWith(NOREPLY, StringComparison.OrdinalIgnoreCase))
                return false;

            var login = author.Email.Substring(0, author.Email.Length - NOREPLY.Length);
            return _logins.Contains(login.Substring(login.IndexOf('+') + 1));
        }

        /// <summary>
        ///     Keeps colors only for own commits. The graph must be generated from the same commits.
        /// </summary>
        public void Highlight(CommitGraph graph, List<Commit> commits)
        {
            foreach (var path in graph.Paths)
                path.IsHighlighted = false;

            foreach (var link in graph.Links)
                link.IsHighlighted = false;

            for (var i = 0; i < commits.Count; i++)
            {
                var isOwn = Contains(commits[i]);
                graph.Dots[i].IsHighlighted = isOwn;
                commits[i].IsHighlightedInGraph = isOwn;
                commits[i].IsMutedInGraph = !isOwn;
                commits[i].IsSelectedByFilter = isOwn;
            }
        }

        private static void Add(HashSet<string> target, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                target.Add(value.Trim());
        }

        private const string NOREPLY = "@users.noreply.github.com";

        private readonly bool _isCommitter = false;
        private readonly HashSet<string> _emails = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _logins = new(StringComparer.OrdinalIgnoreCase);
    }
}
