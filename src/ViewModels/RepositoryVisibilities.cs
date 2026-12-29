using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Asks GitHub whether repositories shown on the welcome page are private. Must be used from the UI thread.
    /// </summary>
    public static class RepositoryVisibilities
    {
        /// <summary>
        ///     Checks new repositories and those which were checked long ago.
        /// </summary>
        public static async Task UpdateAsync()
        {
            // New and outdated repositories are picked up by the running loop.
            if (_isRunning || !Preferences.Instance.IsGitConfigured())
                return;

            _isRunning = true;
            try
            {
                if (FindNext(Preferences.Instance.RepositoryNodes) == null)
                    return;

                await GitHubAccounts.EnsureImportedAsync();

                // Tokens are only kept while the loop is running.
                var secrets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                while (FindNext(Preferences.Instance.RepositoryNodes) is { } node)
                    await CheckAsync(node, secrets);
            }
            catch (Exception e)
            {
                Native.OS.LogException(e);
            }
            finally
            {
                _isRunning = false;
            }
        }

        /// <summary>
        ///     Checks the repository, or all repositories of the group, even if it was done a moment ago.
        /// </summary>
        public static void Refresh(RepositoryNode node)
        {
            MarkOutdated(node);
            _ = UpdateAsync();
        }

        public static string BuildTip(RepositoryNode node)
        {
            return App.Text(node.Visibility == Models.RepositoryVisibility.Internal ? "Welcome.Visibility.Internal" : "Welcome.Visibility.Private");
        }

        private static async Task CheckAsync(RepositoryNode node, Dictionary<string, string> secrets)
        {
            // Set first, so a failed repository can not be selected again by the loop.
            node.VisibilityCheckTime = DateTime.Now + _lifetime;

            var url = node.RemoteURL;
            if (!TryGetPath(node, out var path))
            {
                node.Visibility = Models.RepositoryVisibility.Unknown;
                return;
            }

            var visibility = await QueryAsync(path, GetLogins(url), secrets);
            if (!url.Equals(node.RemoteURL, StringComparison.Ordinal))
            {
                node.VisibilityCheckTime = default;
                return;
            }

            // The last known value is kept if there was no certain answer, for example without internet.
            if (visibility is { } value)
                node.Visibility = value;

            if (visibility is null or Models.RepositoryVisibility.Unknown)
                node.VisibilityCheckTime = DateTime.Now + _retryDelay;
        }

        /// <summary>
        ///     Returns `Unknown` if no account can see the repository, or null if it was not possible to find out.
        /// </summary>
        private static async Task<Models.RepositoryVisibility?> QueryAsync(string path, List<string> logins, Dictionary<string, string> secrets)
        {
            var isCertain = true;
            var tried = new HashSet<string>();

            foreach (var login in logins)
            {
                if (!secrets.TryGetValue(login, out var secret))
                {
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                    secret = await new Commands.GitHubCredential().GetSecretSilentlyAsync(login, timeout.Token);
                    secrets[login] = secret;
                }

                if (string.IsNullOrEmpty(secret))
                {
                    // The default account may be not selected at all.
                    isCertain &= login.Length == 0;
                    continue;
                }

                if (!tried.Add(secret))
                    continue;

                var rs = await RequestAsync(path, secret);
                if (rs is { } found && found != Models.RepositoryVisibility.Unknown)
                    return found;

                isCertain &= rs != null;
            }

            // Public repositories are visible without an account.
            if (tried.Count == 0)
            {
                var rs = await RequestAsync(path, null);
                if (rs is { } found && found != Models.RepositoryVisibility.Unknown)
                    return found;

                isCertain &= rs != null;
            }

            return isCertain ? Models.RepositoryVisibility.Unknown : null;
        }

        private static async Task<Models.RepositoryVisibility?> RequestAsync(string path, string secret)
        {
            try
            {
                // Renamed repositories are redirected. It is done by hand, because `HttpClient` drops the token.
                var uri = new Uri($"https://api.github.com/repos/{path}");
                for (var i = 0; i < 4; i++)
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, uri);
                    req.Headers.UserAgent.ParseAdd("SourceGit");
                    req.Headers.Accept.ParseAdd("application/vnd.github+json");
                    if (secret != null)
                        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);

                    using var rsp = await _client.SendAsync(req);
                    if (rsp.StatusCode == HttpStatusCode.NotFound)
                        return Models.RepositoryVisibility.Unknown;

                    if ((int)rsp.StatusCode is >= 300 and < 400 && rsp.Headers.Location is { } location)
                    {
                        uri = new Uri(uri, location);
                        if (uri.Scheme != Uri.UriSchemeHttps || uri.Host != "api.github.com")
                            return null;

                        continue;
                    }

                    if (!rsp.IsSuccessStatusCode)
                        return null;

                    using var doc = JsonDocument.Parse(await rsp.Content.ReadAsStringAsync());
                    return Parse(doc.RootElement);
                }
            }
            catch
            {
                // No internet or an unexpected answer.
            }

            return null;
        }

        private static Models.RepositoryVisibility? Parse(JsonElement repo)
        {
            if (repo.TryGetProperty("visibility", out var visibility))
            {
                switch (visibility.GetString())
                {
                    case "public":
                        return Models.RepositoryVisibility.Public;
                    case "private":
                        return Models.RepositoryVisibility.Private;
                    case "internal":
                        return Models.RepositoryVisibility.Internal;
                }
            }

            if (repo.TryGetProperty("private", out var isPrivate))
                return isPrivate.GetBoolean() ? Models.RepositoryVisibility.Private : Models.RepositoryVisibility.Public;

            return null;
        }

        /// <summary>
        ///     Accounts to try, the most suitable first. The default account is an empty string.
        /// </summary>
        private static List<string> GetLogins(string url)
        {
            var logins = new List<string>();
            if (Models.GitHubAccount.GetLogin(url) is { } bound)
                logins.Add(bound);

            logins.Add(string.Empty);

            foreach (var account in GitHubAccounts.All)
            {
                if (!logins.Exists(x => Models.GitHubAccount.IsSameLogin(x, account.Login)))
                    logins.Add(account.Login);
            }

            return logins;
        }

        /// <summary>
        ///     Gets `owner/name` of a GitHub repository.
        /// </summary>
        private static bool TryGetPath(RepositoryNode node, out string path)
        {
            path = null;

            if (!node.TryGetVisitURL(out var visit) || !Models.Remote.IsGitHubPage(visit))
                return false;

            var parts = new Uri(visit).AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
                return false;

            path = $"{parts[0]}/{parts[1]}";
            return true;
        }

        private static RepositoryNode FindNext(List<RepositoryNode> nodes)
        {
            foreach (var node in nodes)
            {
                var found = node.IsRepository ? node : FindNext(node.SubNodes);
                if (found != null && found.RemoteURL.Length > 0 && found.VisibilityCheckTime <= DateTime.Now)
                    return found;
            }

            return null;
        }

        private static void MarkOutdated(RepositoryNode node)
        {
            node.VisibilityCheckTime = default;
            foreach (var sub in node.SubNodes)
                MarkOutdated(sub);
        }

        private static readonly TimeSpan _lifetime = TimeSpan.FromHours(1);
        private static readonly TimeSpan _retryDelay = TimeSpan.FromMinutes(5);
        private static readonly HttpClient _client = new(new HttpClientHandler() { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) };
        private static bool _isRunning = false;
    }
}
