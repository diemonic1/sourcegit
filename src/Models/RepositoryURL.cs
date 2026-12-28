using System;

namespace SourceGit.Models
{
    /// <summary>
    ///     Recognizes addresses of remote repositories in a text typed or pasted by the user.
    /// </summary>
    public static class RepositoryURL
    {
        /// <summary>
        ///     Returns an address that can be cloned, or null. Links to pages inside of a GitHub repository,
        ///     links without `https://` and whole `git clone` commands are supported too.
        /// </summary>
        public static string Parse(string text)
        {
            var url = text?.Trim() ?? string.Empty;
            if (url.StartsWith("git clone ", StringComparison.OrdinalIgnoreCase))
                url = url.Substring(10).Trim();

            url = url.Trim('"', '\'').TrimEnd('/');
            if (url.Length == 0 || url.Contains(' '))
                return null;

            if (url.StartsWith("github.com/", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("www.github.com/", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;

            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                uri.Scheme is "http" or "https" &&
                uri.Host is "github.com" or "www.github.com")
            {
                var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                    return null;

                // The user name is kept, since it may select the account.
                var user = string.IsNullOrEmpty(uri.UserInfo) ? string.Empty : $"{uri.UserInfo}@";
                url = $"https://{user}github.com/{parts[0]}/{parts[1]}";
            }

            // Local folders are also valid for `git clone`, but here they are just a text to search.
            var isRemote = url.Contains("://", StringComparison.Ordinal) || Remote.IsSSH(url);
            if (!isRemote || url.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                return null;

            return Remote.IsValidURL(url) ? url : null;
        }

        /// <summary>
        ///     Compares addresses regardless of the protocol, the user name and the `.git` suffix.
        /// </summary>
        public static bool IsSame(string a, string b)
        {
            var normalized = Normalize(a);
            return normalized.Length > 0 && normalized.Equals(Normalize(b), StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string url)
        {
            var value = url?.Trim().TrimEnd('/') ?? string.Empty;

            var scheme = value.IndexOf("://", StringComparison.Ordinal);
            if (scheme >= 0)
                value = value.Substring(scheme + 3);

            var user = value.IndexOf('@');
            if (user >= 0)
                value = value.Substring(user + 1);

            // git@host:owner/repo
            if (scheme < 0)
                value = value.Replace(':', '/');

            if (value.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(0, value.Length - 4);

            return value;
        }
    }
}
