using System;
using System.IO;

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace SourceGit.Views
{
    public partial class MissingRepository : UserControl
    {
        public MissingRepository()
        {
            InitializeComponent();
        }

        private async void OnLocate(object _, RoutedEventArgs e)
        {
            e.Handled = true;

            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null || DataContext is not ViewModels.MissingRepository vm)
                return;

            try
            {
                var options = new FolderPickerOpenOptions() { AllowMultiple = false };

                // Start from the nearest folder that still exists.
                var dir = Path.GetDirectoryName(vm.LastPath);
                while (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    dir = Path.GetDirectoryName(dir);
                if (!string.IsNullOrEmpty(dir))
                    options.SuggestedStartLocation = await topLevel.StorageProvider.TryGetFolderFromPathAsync(dir);

                var selected = await topLevel.StorageProvider.OpenFolderPickerAsync(options);
                if (selected.Count == 1 && selected[0].TryGetLocalPath() is { } folder)
                    await vm.LocateAsync(folder);
            }
            catch (Exception exception)
            {
                Models.Notification.Send(vm.Node.Id, exception.Message, true);
            }
        }

        private void OnCloneAgain(object _, RoutedEventArgs e)
        {
            (DataContext as ViewModels.MissingRepository)?.CloneAgain();
            e.Handled = true;
        }

        private void OnRemove(object _, RoutedEventArgs e)
        {
            (DataContext as ViewModels.MissingRepository)?.Remove();
            e.Handled = true;
        }
    }
}
