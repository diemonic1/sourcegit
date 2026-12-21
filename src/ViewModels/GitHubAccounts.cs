using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Avalonia.Collections;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     An item of the account selector. `Login` is null for the default account.
    /// </summary>
    public record GitHubAccountChoice(string Login, string Title, string Description, Models.GitHubAccount Account)
    {
        public Models.User User => Models.GitHubAccount.ToUser(Login);
    }

    /// <summary>
    ///     Accounts of the user and their bindings to repositories. Must be used from the UI thread.
    /// </summary>
    public static partial class GitHubAccounts
    {
        public static AvaloniaList<Models.GitHubAccount> All => Preferences.Instance.GitHubAccounts;

        public static Models.GitHubAccount Find(string login)
        {
            foreach (var account in All)
            {
                if (Models.GitHubAccount.IsSameLogin(account.Login, login))
                    return account;
            }

            return null;
        }

        /// <summary>
        ///     Picks up the accounts already signed in on this computer when it is used for the first time.
        /// </summary>
        public static async Task EnsureImportedAsync()
        {
            if (Preferences.Instance.HasImportedGitHubAccounts || !Preferences.Instance.IsGitConfigured())
                return;

            Preferences.Instance.HasImportedGitHubAccounts = true;
            await ImportAsync();
        }

        /// <summary>
        ///     Adds accounts which are signed in but missing in the list. Returns the count of them.
        /// </summary>
        public static async Task<int> ImportAsync()
        {
            var added = 0;
            foreach (var login in await new Commands.GitHubCredential().ListAsync())
            {
                if (Find(login) == null && await AddAsync(login))
                    added++;
            }

            if (added > 0)
                Preferences.Instance.Save();

            return added;
        }

        /// <summary>
        ///     Returns an error message, or null if succeeded.
        /// </summary>
        public static async Task<string> LoginWithBrowserAsync(CancellationToken token)
        {
            var rs = await new Commands.GitHubCredential().LoginWithBrowserAsync(token);
            if (token.IsCancellationRequested)
                return null;

            if (!rs.IsSuccess)
                return string.IsNullOrEmpty(rs.StdErr) ? App.Text("GitHubAccounts.LoginFailed") : rs.StdErr;

            var added = await ImportAsync();
            return added > 0 ? null : App.Text("GitHubAccounts.AlreadyAdded");
        }

        /// <summary>
        ///     Returns an error message, or null if succeeded.
        /// </summary>
        public static async Task<string> LoginWithTokenAsync(string secret)
        {
            string login;

            try
            {
                using var doc = await RequestAsync("https://api.github.com/user", secret);
                login = GetString(doc, "login");
            }
            catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return App.Text("GitHubAccounts.BadToken");
            }
            catch (Exception e)
            {
                return e.Message;
            }

            var rs = await new Commands.GitHubCredential().StoreAsync(login, secret);
            if (!rs.IsSuccess)
                return string.IsNullOrEmpty(rs.StdErr) ? App.Text("GitHubAccounts.LoginFailed") : rs.StdErr;

            if (Find(login) == null)
                await AddAsync(login);

            Preferences.Instance.Save();
            return null;
        }

        /// <summary>
        ///     Signs out and forgets the account. Returns an error message, or null if succeeded.
        /// </summary>
        public static async Task<string> RemoveAsync(Models.GitHubAccount account)
        {
            var signedIn = await new Commands.GitHubCredential().ListAsync();
            if (signedIn.Exists(x => Models.GitHubAccount.IsSameLogin(x, account.Login)))
            {
                var rs = await new Commands.GitHubCredential().LogoutAsync(account.Login);
                if (!rs.IsSuccess)
                    return string.IsNullOrEmpty(rs.StdErr) ? App.Text("GitHubAccounts.LoginFailed") : rs.StdErr;
            }

            All.Remove(account);
            Preferences.Instance.Save();
            return null;
        }

        /// <summary>
        ///     Builds items for the account selector. The current login is always included, even if it is not signed in.
        /// </summary>
        public static List<GitHubAccountChoice> GetChoices(string current)
        {
            var choices = new List<GitHubAccountChoice>
            {
                new(null, App.Text("GitHubAccounts.Default"), App.Text("GitHubAccounts.Default.Desc"), null)
            };

            foreach (var account in All)
                choices.Add(new(account.Login, account.Login, account.AuthorEmail, account));

            if (!string.IsNullOrEmpty(current) && Find(current) == null)
                choices.Add(new(current, current, App.Text("GitHubAccounts.NotSignedIn"), null));

            return choices;
        }

        public static int IndexOf(List<GitHubAccountChoice> choices, string login)
        {
            var idx = choices.FindIndex(x => Models.GitHubAccount.IsSameLogin(x.Login, login));
            return Math.Max(idx, 0);
        }

        /// <summary>
        ///     The whole repository uses one account, so the first bound remote defines it.
        /// </summary>
        public static string GetLogin(List<Models.Remote> remotes)
        {
            foreach (var remote in remotes ?? [])
            {
                var login = Models.GitHubAccount.GetLogin(remote.URL);
                if (login != null)
                    return login;
            }

            return null;
        }

        /// <summary>
        ///     Binds all GitHub remotes of the repository to the given login. Pass null to use the default account.
        /// </summary>
        public static async Task<bool> BindRemotesAsync(string repo, List<Models.Remote> remotes, string login, Models.ICommandLog log)
        {
            foreach (var remote in remotes)
            {
                var url = Models.GitHubAccount.SetLogin(remote.URL, login);
                if (url != remote.URL && !await new Commands.Remote(repo).Use(log).SetURLAsync(remote.Name, url, false, false))
                    return false;

                // `PushURL` is empty if it is not set separately.
                var pushURL = Models.GitHubAccount.SetLogin(remote.PushURL, login);
                if (!string.IsNullOrEmpty(pushURL) &&
                    pushURL != remote.PushURL &&
                    !await new Commands.Remote(repo).Use(log).SetURLAsync(remote.Name, pushURL, false, true))
                    return false;
            }

            return true;
        }

        /// <summary>
        ///     Makes git sign commits in the repository as the given account. Pass null to use the author from git settings.
        /// </summary>
        public static async Task SetAuthorAsync(string repo, Models.GitHubAccount account, Models.ICommandLog log)
        {
            if (account == null)
            {
                // Never touch the author that was not set by this app.
                var local = await new Commands.QueryAuthor(repo).GetAsync(true);
                foreach (var one in All)
                {
                    if (local.Email.Length > 0 && local.Email.Equals(one.AuthorEmail, StringComparison.OrdinalIgnoreCase))
                    {
                        await new Commands.Config(repo).Use(log).SetAsync("user.name", null);
                        await new Commands.Config(repo).Use(log).SetAsync("user.email", null);
                        break;
                    }
                }

                return;
            }

            // The right author may already come from the global settings (`includeIf`, for example).
            var actual = await new Commands.QueryAuthor(repo).GetAsync(false);
            if (!string.IsNullOrWhiteSpace(account.AuthorName) && actual.Name != account.AuthorName)
                await new Commands.Config(repo).Use(log).SetAsync("user.name", account.AuthorName);
            if (!string.IsNullOrWhiteSpace(account.AuthorEmail) && actual.Email != account.AuthorEmail)
                await new Commands.Config(repo).Use(log).SetAsync("user.email", account.AuthorEmail);
        }

        /// <summary>
        ///     Finds which account is used by known repositories: owner of the remote repository -> login.
        /// </summary>
        public static Dictionary<string, string> GetLoginsByOwner(List<string> repositories)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var repo in repositories)
            {
                foreach (var url in ReadRemoteURLs(repo))
                {
                    if (Models.GitHubAccount.GetLogin(url) is { } login)
                        map.TryAdd(Models.GitHubAccount.GetOwner(url), login);
                }
            }

            return map;
        }

        public static List<string> GetKnownRepositories()
        {
            var outs = new List<string>();
            CollectRepositories(outs, Preferences.Instance.RepositoryNodes);
            return outs;
        }

        private static void CollectRepositories(List<string> outs, List<RepositoryNode> nodes)
        {
            foreach (var node in nodes)
            {
                if (node.IsRepository)
                    outs.Add(node.Id);
                else
                    CollectRepositories(outs, node.SubNodes);
            }
        }

        private static List<string> ReadRemoteURLs(string repo)
        {
            var urls = new List<string>();
            try
            {
                // Reading the file is much faster than starting git for each repository.
                var file = Path.Combine(repo, ".git", "config");
                if (File.Exists(file))
                {
                    foreach (Match match in REG_CONFIG_URL().Matches(File.ReadAllText(file)))
                        urls.Add(match.Groups[1].Value);
                }
            }
            catch
            {
                // Ignore repositories that can not be read.
            }

            return urls;
        }

        private static async Task<bool> AddAsync(string login)
        {
            var (name, email) = await FindAuthorAsync(login);

            // It may be added by another call while we were waiting.
            if (Find(login) != null)
                return false;

            All.Add(new Models.GitHubAccount { Login = login, AuthorName = name, AuthorEmail = email });
            return true;
        }

        private static async Task<(string Name, string Email)> FindAuthorAsync(string login)
        {
            var global = await new Commands.QueryAuthor(null).GetAsync(false);
            var defaultLogin = await new Commands.Config(null).GetAsync("credential.https://github.com.username");
            if (Models.GitHubAccount.IsSameLogin(login, defaultLogin) && global.Email.Length > 0)
                return global;

            // Use the author from a repository which is already bound to this account.
            var repositories = GetKnownRepositories();
            var bound = await Task.Run(() => repositories.Find(repo =>
                ReadRemoteURLs(repo).Exists(url => Models.GitHubAccount.IsSameLogin(Models.GitHubAccount.GetLogin(url), login))));
            if (bound != null)
            {
                var author = await new Commands.QueryAuthor(bound).GetAsync(false);
                if (author.Email.Length > 0 && author.Email != global.Email)
                    return author;
            }

            try
            {
                using var doc = await RequestAsync($"https://api.github.com/users/{login}", null);
                var name = GetString(doc, "name");
                var id = doc.RootElement.GetProperty("id").GetInt64();
                return (string.IsNullOrWhiteSpace(name) ? login : name, $"{id}+{login}@users.noreply.github.com");
            }
            catch
            {
                return (login, $"{login}@users.noreply.github.com");
            }
        }

        private static async Task<JsonDocument> RequestAsync(string url, string secret)
        {
            using var client = new HttpClient() { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SourceGit");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            if (secret != null)
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);

            using var rsp = await client.GetAsync(url);
            rsp.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await rsp.Content.ReadAsStringAsync());
        }

        private static string GetString(JsonDocument doc, string key)
        {
            return doc.RootElement.TryGetProperty(key, out var value) ? value.GetString() : null;
        }

        [GeneratedRegex(@"^\s*url\s*=\s*(\S+)", RegexOptions.Multiline)]
        private static partial Regex REG_CONFIG_URL();
    }
}
