using System;

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    /// <summary>
    ///     A grid of images found in a repository. `DataContext` must be `ViewModels.RepositoryIconPicker`.
    /// </summary>
    public partial class RepositoryIconPicker : UserControl
    {
        public event EventHandler<string> FileSelected;

        public RepositoryIconPicker()
        {
            InitializeComponent();
        }

        protected override async void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            SearchBox.Focus();

            if (DataContext is ViewModels.RepositoryIconPicker { IsLoading: true } vm)
                await vm.LoadAsync();
        }

        private void OnSelectFile(object sender, RoutedEventArgs e)
        {
            if (sender is Button { DataContext: ViewModels.RepositoryIconFile file })
                FileSelected?.Invoke(this, file.FullPath);

            e.Handled = true;
        }
    }
}
