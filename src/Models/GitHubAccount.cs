using System;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.Models
{
    /// <summary>
    ///     A GitHub account known to this app. The access token is NOT stored here, it is kept by Git Credential Manager.
    /// </summary>
    public partial class GitHubAccount : ObservableObject
    {
        public string Login
        {
            get => _login;
            set => SetProperty(ref _login, value);
        }

        /// <summary>
        ///     Name used to sign commits.
        /// </summary>
        public string AuthorName
        {
            get => _authorName;
            set => SetProperty(ref _authorName, value);
        }

        /// <summary>
        ///     Email used to sign commits.
        /// </summary>
        public string AuthorEmail
        {
            get => _authorEmail;
            set => SetProperty(ref _authorEmail, value);
        }

        [JsonIgnore]
        public User User => ToUser(_login);

        /// <summary>
        ///     `AvatarManager` downloads avatars from GitHub for such emails.
        /// </summary>
        public static User ToUser(string login)
        {
            return string.IsNullOrEmpty(login) ? null : User.FindOrAdd($"{login}±{login}@users.noreply.github.com");
        }

        public static bool IsSameLogin(string l, string r)
        {
            return string.Equals(l, r, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsGitHubURL(string url)
        {
            return !string.IsNullOrEmpty(url) && REG_URL().IsMatch(url);
        }

        /// <summary>
        ///     Gets the login from `https://LOGIN@github.com/...`. This is also how Fork binds a remote to an account.
        /// </summary>
        public static string GetLogin(string url)
        {
            if (string.IsNullOrEmpty(url))
                return null;

            var user = REG_URL().Match(url).Groups["user"].Value;
            return IsLogin(user) ? user : null;
        }

        public static string GetOwner(string url)
        {
            return string.IsNullOrEmpty(url) ? string.Empty : REG_URL().Match(url).Groups["owner"].Value;
        }

        /// <summary>
        ///     Binds the url to an account. Pass null to use the default one.
        ///     Urls that are not from GitHub or contain a custom secret are returned as they are.
        /// </summary>
        public static string SetLogin(string url, string login)
        {
            if (string.IsNullOrEmpty(url))
                return url;

            var match = REG_URL().Match(url);
            if (!match.Success)
                return url;

            var user = match.Groups["user"].Value;
            if (user.Length > 0 && !IsLogin(user))
                return url;

            var prefix = string.IsNullOrEmpty(login) ? string.Empty : $"{login}@";
            return $"https://{prefix}{url.Substring(match.Groups["host"].Index)}";
        }

        private static bool IsLogin(string user)
        {
            return REG_LOGIN().IsMatch(user) &&
                !user.StartsWith("ghp_", StringComparison.Ordinal) &&
                !user.StartsWith("gho_", StringComparison.Ordinal) &&
                !user.StartsWith("github_pat_", StringComparison.Ordinal);
        }

        [GeneratedRegex(@"^https://(?:(?<user>[^@/]*)@)?(?<host>github\.com/)(?<owner>[^/]*)", RegexOptions.IgnoreCase)]
        private static partial Regex REG_URL();

        // `_` is allowed for enterprise managed users.
        [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_\-]{0,49}$")]
        private static partial Regex REG_LOGIN();

        private string _login = string.Empty;
        private string _authorName = string.Empty;
        private string _authorEmail = string.Empty;
    }
}
