using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    /// <summary>
    ///     Selects a GitHub account. The button next to it opens the accounts page of preferences.
    /// </summary>
    public partial class GitHubAccountSelector : UserControl
    {
        public static readonly DirectProperty<GitHubAccountSelector, List<ViewModels.GitHubAccountChoice>> AccountsProperty =
            AvaloniaProperty.RegisterDirect<GitHubAccountSelector, List<ViewModels.GitHubAccountChoice>>(
                nameof(Accounts),
                static o => o.Accounts,
                static (o, v) => o.Accounts = v);

        public List<ViewModels.GitHubAccountChoice> Accounts
        {
            get => _accounts;
            set => SetAndRaise(AccountsProperty, ref _accounts, value);
        }

        public static readonly DirectProperty<GitHubAccountSelector, ViewModels.GitHubAccountChoice> SelectedAccountProperty =
            AvaloniaProperty.RegisterDirect<GitHubAccountSelector, ViewModels.GitHubAccountChoice>(
                nameof(SelectedAccount),
                static o => o.SelectedAccount,
                static (o, v) => o.SelectedAccount = v,
                defaultBindingMode: BindingMode.TwoWay);

        public ViewModels.GitHubAccountChoice SelectedAccount
        {
            get => _selectedAccount;
            set => SetAndRaise(SelectedAccountProperty, ref _selectedAccount, value);
        }

        /// <summary>
        ///     Raised after the accounts page was closed.
        /// </summary>
        public event EventHandler AccountsChanged;

        public GitHubAccountSelector()
        {
            InitializeComponent();
        }

        private async void OnManageAccounts(object _, RoutedEventArgs e)
        {
            e.Handled = true;

            var dialog = new Preferences();
            dialog.ShowAccounts();

            if (this.ShowDialogAsync(dialog) is { } task)
            {
                await task;
                AccountsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private List<ViewModels.GitHubAccountChoice> _accounts = null;
        private ViewModels.GitHubAccountChoice _selectedAccount = null;
    }
}
