using System;

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace SourceGit.Views
{
    public partial class LookAndFeelPage : UserControl
    {
        public LookAndFeelPage()
        {
            DataContext = new ViewModels.LookAndFeelPage();
            InitializeComponent();
            ActualThemeVariantChanged += (_, _) => (DataContext as ViewModels.LookAndFeelPage)?.RefreshSizeColors();
        }

        private void ResetSizeColors(object _, RoutedEventArgs e)
        {
            (DataContext as ViewModels.LookAndFeelPage)?.ResetSizeColors();
            e.Handled = true;
        }

        private async void SelectThemeOverrideFile(object _, RoutedEventArgs e)
        {
            if (TopLevel.GetTopLevel(this) is not Window owner)
                return;

            var options = new FilePickerOpenOptions()
            {
                FileTypeFilter = [new FilePickerFileType("Theme Overrides File") { Patterns = ["*.json"] }],
                AllowMultiple = false,
            };

            try
            {
                var selected = await owner.StorageProvider.OpenFilePickerAsync(options);
                if (selected is { Count: 1 })
                    ViewModels.Preferences.Instance.ThemeOverrides = selected[0].Path.LocalPath;
            }
            catch (Exception ex)
            {
                await new Alert().ShowAsync(owner, $"Failed to select theme override file: {ex.Message}", true);
            }

            e.Handled = true;
        }

        private void OpenThemeRepository(object _, RoutedEventArgs e)
        {
            Native.OS.OpenBrowser("https://github.com/sourcegit-org/sourcegit-theme");
            e.Handled = true;
        }

        private async void OnUseNativeWindowFrameChanged(object sender, RoutedEventArgs e)
        {
            // It is also raised when the saved value is loaded.
            var pref = ViewModels.Preferences.Instance;
            if (sender is CheckBox box && pref.UseSystemWindowFrame != (box.IsChecked == true))
            {
                pref.UseSystemWindowFrame = box.IsChecked == true;
                await this.ShowDialogAsync(new ConfirmRestart());
            }

            e.Handled = true;
        }
    }
}
