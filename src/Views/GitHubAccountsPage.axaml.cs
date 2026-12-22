using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class GitHubAccountsPage : UserControl
    {
        public GitHubAccountsPage()
        {
            DataContext = _page;
            InitializeComponent();
        }

        protected override async void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            await _page.LoadAsync();
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            _page.CancelLogin();
            base.OnUnloaded(e);
        }

        private void OnVisitGravatar(object _, PointerPressedEventArgs e)
        {
            Native.OS.OpenBrowser("https://gravatar.com/profile");
            e.Handled = true;
        }

        private void OnVisitGitHubProfile(object _, PointerPressedEventArgs e)
        {
            Native.OS.OpenBrowser("https://github.com/settings/profile");
            e.Handled = true;
        }

        private async void OnLoginWithBrowser(object _, RoutedEventArgs e)
        {
            e.Handled = true;
            await _page.LoginWithBrowserAsync();
        }

        private void OnCancelLogin(object _, RoutedEventArgs e)
        {
            _page.CancelLogin();
            e.Handled = true;
        }

        private async void OnImport(object _, RoutedEventArgs e)
        {
            e.Handled = true;
            await _page.ImportAsync();
        }

        private async void OnLoginWithToken(object _, RoutedEventArgs e)
        {
            e.Handled = true;
            await _page.LoginWithTokenAsync();
        }

        private void OnCreateToken(object _, RoutedEventArgs e)
        {
            Native.OS.OpenBrowser("https://github.com/settings/tokens/new?scopes=repo,workflow&description=SourceGit");
            e.Handled = true;
        }

        private async void OnRemove(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            if (sender is not Button { DataContext: Models.GitHubAccount account } || TopLevel.GetTopLevel(this) is not Window owner)
                return;

            var confirm = new Confirm();
            confirm.SetData(App.Text("GitHubAccounts.Remove.Confirm", account.Login), Models.ConfirmButtonType.YesNo);
            if (await confirm.ShowDialog<bool>(owner))
                await _page.RemoveAsync(account);
        }

        private readonly ViewModels.GitHubAccountsPage _page = new();
    }
}
