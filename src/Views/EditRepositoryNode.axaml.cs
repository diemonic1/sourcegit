using System;

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace SourceGit.Views
{
    public partial class EditRepositoryNode : UserControl
    {
        public EditRepositoryNode()
        {
            InitializeComponent();
        }

        private void OnBookmarkSelected(object sender, EventArgs e)
        {
            (DataContext as ViewModels.EditRepositoryNode)?.ClearIcon();
        }

        private void OnFindIcon(object sender, RoutedEventArgs e)
        {
            (DataContext as ViewModels.EditRepositoryNode)?.FindIcon();
            e.Handled = true;
        }

        private async void OnSelectIcon(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (storage == null || DataContext is not ViewModels.EditRepositoryNode vm)
                return;

            try
            {
                var selected = await storage.OpenFilePickerAsync(new FilePickerOpenOptions()
                {
                    FileTypeFilter = [new FilePickerFileType("Icons") { Patterns = Models.RepositoryIcon.SupportedPatterns }],
                    SuggestedStartLocation = await storage.TryGetFolderFromPathAsync(vm.Target),
                    AllowMultiple = false,
                });

                if (selected is { Count: 1 })
                    vm.SelectIcon(selected[0].Path.LocalPath);
            }
            catch (Exception ex)
            {
                Models.Notification.Send(null, $"Failed to select icon: {ex.Message}", true);
            }
        }
    }
}
