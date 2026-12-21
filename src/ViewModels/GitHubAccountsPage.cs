using System;
using System.Threading;
using System.Threading.Tasks;

using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Accounts page of preferences.
    /// </summary>
    public class GitHubAccountsPage : ObservableObject
    {
        public AvaloniaList<Models.GitHubAccount> Accounts => GitHubAccounts.All;

        public string Token
        {
            get => _token;
            set => SetProperty(ref _token, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set => SetProperty(ref _isBusy, value);
        }

        public bool IsWaitingForBrowser
        {
            get => _isWaitingForBrowser;
            private set => SetProperty(ref _isWaitingForBrowser, value);
        }

        public string Message
        {
            get => _message;
            private set => SetProperty(ref _message, value);
        }

        public Task LoadAsync()
        {
            return RunAsync(async () =>
            {
                await GitHubAccounts.EnsureImportedAsync();
                return null;
            });
        }

        public Task ImportAsync()
        {
            return RunAsync(async () =>
            {
                var count = await GitHubAccounts.ImportAsync();
                return count > 0 ? null : App.Text("GitHubAccounts.NothingToImport");
            });
        }

        public async Task LoginWithBrowserAsync()
        {
            if (_isBusy)
                return;

            using var cancellation = new CancellationTokenSource();
            _cancellation = cancellation;
            IsWaitingForBrowser = true;
            await RunAsync(() => GitHubAccounts.LoginWithBrowserAsync(cancellation.Token));
            IsWaitingForBrowser = false;
            _cancellation = null;
        }

        public void CancelLogin()
        {
            _cancellation?.Cancel();
        }

        public async Task LoginWithTokenAsync()
        {
            var token = _token.Trim();
            if (_isBusy || token.Length == 0)
                return;

            await RunAsync(async () =>
            {
                var err = await GitHubAccounts.LoginWithTokenAsync(token);
                if (err == null)
                    Token = string.Empty;
                return err;
            });
        }

        public Task RemoveAsync(Models.GitHubAccount account)
        {
            return RunAsync(() => GitHubAccounts.RemoveAsync(account));
        }

        private async Task RunAsync(Func<Task<string>> action)
        {
            if (_isBusy)
                return;

            IsBusy = true;
            Message = null;

            try
            {
                Message = await action();
            }
            catch (Exception e)
            {
                Message = e.Message;
            }

            IsBusy = false;
        }

        private string _token = string.Empty;
        private bool _isBusy = false;
        private bool _isWaitingForBrowser = false;
        private string _message = null;
        private CancellationTokenSource _cancellation = null;
    }
}
