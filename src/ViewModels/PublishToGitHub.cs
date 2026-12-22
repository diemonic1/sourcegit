using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Creates a repository on GitHub, adds it as `origin` and pushes the current branch.
    ///     Shown instead of `Push` if the repository has no remotes.
    /// </summary>
    public partial class PublishToGitHub : Popup
    {
        public List<GitHubAccountChoice> Accounts
        {
            get => _accounts;
            private set => SetProperty(ref _accounts, value);
        }

        public GitHubAccountChoice SelectedAccount
        {
            get => _selectedAccount;
            set => SetProperty(ref _selectedAccount, value);
        }

        [Required(ErrorMessage = "Repository name is required")]
        [RegularExpression(@"^(?!\.{1,2}$)[A-Za-z0-9._\-]{1,100}$", ErrorMessage = "Only latin letters, digits, '-', '_' and '.' are allowed")]
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value, true);
        }

        public string Description
        {
            get;
            set;
        } = string.Empty;

        public bool IsPrivate
        {
            get;
            set;
        } = true;

        /// <summary>
        ///     There is no branch to push before the first commit, so it is made automatically.
        /// </summary>
        public bool HasNoCommits
        {
            get => _hasNoCommits;
            private set => SetProperty(ref _hasNoCommits, value);
        }

        public PublishToGitHub(Repository repo)
        {
            _repo = repo;
            CanTerminate = true;

            // GitHub does the same replacement.
            var folder = Path.GetFileName(Path.TrimEndingDirectorySeparator(repo.FullPath));
            _name = REG_BAD_CHARS().Replace(folder, "-").Trim('-');

            Reload(null);
            _ = LoadAsync();
        }

        /// <summary>
        ///     Updates the list after accounts were changed in preferences.
        /// </summary>
        public void Reload(string login)
        {
            Accounts = GitHubAccounts.GetChoices(null);
            SelectedAccount = Accounts[GitHubAccounts.IndexOf(Accounts, login)];
        }

        public override async Task<bool> Sure()
        {
            using var lockWatcher = _repo.LockWatcher();
            using var cancellation = new CancellationTokenSource();
            _cancellation = cancellation;

            var log = _repo.CreateLog("Publish to GitHub");
            Use(log);

            try
            {
                return await PublishAsync(log, cancellation.Token);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                return false;
            }
            catch (Exception e)
            {
                log.AppendLine(e.Message);
                _repo.SendNotification(e.Message, true);
                return false;
            }
            finally
            {
                _cancellation = null;
                log.Complete();
            }
        }

        public override void Terminate()
        {
            _cancellation?.Cancel();
        }

        private async Task LoadAsync()
        {
            HasNoCommits = await QueryHeadAsync() == null;
            await GitHubAccounts.EnsureImportedAsync();

            // Prefer the account whose email signs commits in this repository.
            var author = await new Commands.QueryAuthor(_repo.FullPath).GetAsync(false);
            if (InProgress || _selectedAccount?.Login != null)
                return;

            string login = null;
            foreach (var account in GitHubAccounts.All)
            {
                if (author.Email.Length > 0 && author.Email.Equals(account.AuthorEmail, StringComparison.OrdinalIgnoreCase))
                {
                    login = account.Login;
                    break;
                }
            }

            Reload(login);
        }

        private async Task<bool> PublishAsync(CommandLog log, CancellationToken token)
        {
            var account = _selectedAccount;
            ProgressDescription = "Signing in to GitHub ...";

            var secret = await new Commands.GitHubCredential().GetSecretAsync(account?.Login, token);
            token.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(secret))
                throw new InvalidOperationException(App.Text("PublishToGitHub.NotSignedIn"));

            log.AppendLine($"$ POST {API_URL}\n");
            ProgressDescription = $"Creating '{_name}' on GitHub ...";
            var url = await CreateAsync(secret, token);
            log.AppendLine(url);

            // The repository exists on GitHub from now on, so never return false: a retry would try to create it again.
            var remote = new Models.Remote() { Name = "origin", URL = Models.GitHubAccount.SetLogin(url, account?.Login) };
            if (await new Commands.Remote(_repo.FullPath).Use(log).AddAsync(remote.Name, remote.URL))
            {
                if (account?.Account != null)
                    await GitHubAccounts.SetAuthorAsync(_repo.FullPath, account.Account, log);

                await PushAsync(remote, log, token);
            }

            _repo.MarkFetched();
            _repo.MarkBranchesDirtyManually();
            return true;
        }

        private async Task PushAsync(Models.Remote remote, CommandLog log, CancellationToken token)
        {
            if (token.IsCancellationRequested ||
                !await new Commands.InitialCommit(_repo.FullPath, _repo.FullPath, false).Use(log).RunAsync())
                return;

            var name = await new Commands.QueryCurrentBranch(_repo.FullPath).GetResultAsync();
            if (string.IsNullOrEmpty(name))
                return;

            var branch = new Models.Branch() { Name = name };
            await new Commands.Push(_repo.FullPath, branch, remote, branch, false, false, true, false, false)
                .WithCancellation(token)
                .Use(log)
                .ExecAsync();
        }

        private Task<string> QueryHeadAsync()
        {
            return new Commands.QueryRevisionByRefName(_repo.FullPath, "--quiet --verify HEAD").GetResultAsync();
        }

        /// <summary>
        ///     Returns the url of the created repository.
        /// </summary>
        private async Task<string> CreateAsync(string secret, CancellationToken token)
        {
            using var body = new MemoryStream();
            await using (var writer = new Utf8JsonWriter(body))
            {
                writer.WriteStartObject();
                writer.WriteString("name", _name);
                writer.WriteString("description", Description?.Trim() ?? string.Empty);
                writer.WriteBoolean("private", IsPrivate);
                writer.WriteEndObject();
            }

            using var client = new HttpClient() { Timeout = TimeSpan.FromSeconds(30) };
            using var req = new HttpRequestMessage(HttpMethod.Post, API_URL);
            req.Headers.UserAgent.ParseAdd("SourceGit");
            req.Headers.Accept.ParseAdd("application/vnd.github+json");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
            req.Content = new StringContent(Encoding.UTF8.GetString(body.ToArray()), Encoding.UTF8, "application/json");

            using var rsp = await client.SendAsync(req, token);
            var content = await rsp.Content.ReadAsStringAsync(token);
            if (rsp.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(content);
                return doc.RootElement.GetProperty("clone_url").GetString();
            }

            throw new InvalidOperationException(rsp.StatusCode switch
            {
                HttpStatusCode.Unauthorized => App.Text("PublishToGitHub.NotSignedIn"),
                HttpStatusCode.Forbidden or HttpStatusCode.NotFound => $"{App.Text("PublishToGitHub.NoAccess")}\n\n{ParseError(content)}",
                _ => $"GitHub: {ParseError(content)} ({(int)rsp.StatusCode})",
            });
        }

        private static string ParseError(string content)
        {
            try
            {
                using var doc = JsonDocument.Parse(content);
                var lines = new List<string>();
                if (doc.RootElement.TryGetProperty("message", out var message))
                    lines.Add(message.GetString());

                // For example, `name already exists on this account`.
                if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
                {
                    foreach (var error in errors.EnumerateArray())
                    {
                        if (error.ValueKind == JsonValueKind.Object && error.TryGetProperty("message", out var detail))
                            lines.Add(detail.GetString());
                    }
                }

                return string.Join("\n", lines);
            }
            catch (JsonException)
            {
                return string.Empty;
            }
        }

        [GeneratedRegex(@"[^A-Za-z0-9._\-]+")]
        private static partial Regex REG_BAD_CHARS();

        private const string API_URL = "https://api.github.com/user/repos";

        private readonly Repository _repo;
        private List<GitHubAccountChoice> _accounts = [];
        private GitHubAccountChoice _selectedAccount = null;
        private string _name = string.Empty;
        private bool _hasNoCommits = false;
        private CancellationTokenSource _cancellation = null;
    }
}
