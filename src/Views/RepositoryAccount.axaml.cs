using System;

using Avalonia.Controls;

namespace SourceGit.Views
{
    public partial class RepositoryAccount : UserControl
    {
        public RepositoryAccount()
        {
            InitializeComponent();
        }

        private void OnAccountsChanged(object _1, EventArgs _2)
        {
            if (DataContext is ViewModels.RepositoryAccount vm)
                vm.Reload(vm.SelectedAccount?.Login);
        }
    }
}
