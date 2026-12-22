using System;

using Avalonia.Controls;

namespace SourceGit.Views
{
    public partial class PublishToGitHub : UserControl
    {
        public PublishToGitHub()
        {
            InitializeComponent();
        }

        private void OnAccountsChanged(object _1, EventArgs _2)
        {
            if (DataContext is ViewModels.PublishToGitHub vm)
                vm.Reload(vm.SelectedAccount?.Login);
        }
    }
}
