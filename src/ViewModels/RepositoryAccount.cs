using System.Collections.Generic;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Popup to view and change the GitHub account of a repository.
    /// </summary>
    public class RepositoryAccount : Popup
    {
        public List<GitHubAccountChoice> Accounts
        {
            get => _accounts;
            private set => SetProperty(ref _accounts, value);
        }

        public GitHubAccountChoice SelectedAccount
        {
            get => _selectedAccount;
            set
            {
                if (SetProperty(ref _selectedAccount, value))
                    OnPropertyChanged(nameof(Author));
            }
        }

        /// <summary>
        ///     The author of commits after the selected account is applied.
        /// </summary>
        public string Author
        {
            get
            {
                if (_selectedAccount?.Account is { } account)
                    return $"{account.AuthorName} <{account.AuthorEmail}>";

                if (Models.GitHubAccount.IsSameLogin(_selectedAccount?.Login, _current))
                    return _actualAuthor;

                return App.Text("GitHubAccounts.AuthorFromGit");
            }
        }

        /// <summary>
        ///     The author that git uses now.
        /// </summary>
        public string ActualAuthor
        {
            get => _actualAuthor;
            private set => SetProperty(ref _actualAuthor, value);
        }

        public bool HasGitHubRemote
        {
            get;
        }

        public RepositoryAccount(Repository repo)
        {
            _repo = repo;
            _current = GitHubAccounts.GetLogin(repo.Remotes);
            HasGitHubRemote = repo.Remotes.Exists(x => Models.GitHubAccount.IsGitHubURL(x.URL));
            Reload(_current);
            _ = LoadAsync();
        }

        /// <summary>
        ///     Updates the list after accounts were changed in preferences.
        /// </summary>
        public void Reload(string login)
        {
            Accounts = GitHubAccounts.GetChoices(_current);
            SelectedAccount = Accounts[GitHubAccounts.IndexOf(Accounts, login)];
        }

        public override async Task<bool> Sure()
        {
            if (_selectedAccount == null)
                return false;

            using var lockWatcher = _repo.LockWatcher();
            ProgressDescription = "Changing account ...";

            var log = _repo.CreateLog("Change Account");
            Use(log);

            var succ = await GitHubAccounts.BindRemotesAsync(_repo.FullPath, _repo.Remotes, _selectedAccount.Login, log);
            if (succ && (_selectedAccount.Account != null || _selectedAccount.Login == null))
                await GitHubAccounts.SetAuthorAsync(_repo.FullPath, _selectedAccount.Account, log);

            log.Complete();
            _repo.MarkBranchesDirtyManually();
            return succ;
        }

        private async Task LoadAsync()
        {
            var author = await new Commands.QueryAuthor(_repo.FullPath).GetAsync(false);
            ActualAuthor = $"{author.Name} <{author.Email}>";
            OnPropertyChanged(nameof(Author));

            if (!Preferences.Instance.HasImportedGitHubAccounts)
            {
                await GitHubAccounts.EnsureImportedAsync();
                Reload(_selectedAccount?.Login);
            }
        }

        private readonly Repository _repo = null;
        private readonly string _current = null;
        private List<GitHubAccountChoice> _accounts = [];
        private GitHubAccountChoice _selectedAccount = null;
        private string _actualAuthor = string.Empty;
    }
}
