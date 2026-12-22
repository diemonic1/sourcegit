using System;
using System.IO;

using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace SourceGit.Views
{
    public partial class GitMissing : ChromelessWindow
    {
        public event Action GitFound;

        public GitMissing()
        {
            InitializeComponent();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            if (!_isGitFound)
                App.Quit(0);
        }

        private void OnOpenWebsite(object _, RoutedEventArgs e)
        {
            Native.OS.OpenBrowser("https://git-scm.com/");
            e.Handled = true;
        }

        private void OnCheck(object _, RoutedEventArgs e)
        {
            Native.ProcessPath.Refresh();
            Use(Native.OS.FindGitExecutable());
            e.Handled = true;
        }

        private async void OnSelectFile(object _, RoutedEventArgs e)
        {
            e.Handled = true;

            try
            {
                var pattern = OperatingSystem.IsWindows() ? "git.exe" : "git";
                var selected = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions()
                {
                    FileTypeFilter = [new FilePickerFileType("Git Executable") { Patterns = [pattern] }],
                    AllowMultiple = false,
                });

                if (selected.Count == 1 && selected[0].TryGetLocalPath() is { } file)
                    Use(file);
            }
            catch (Exception exception)
            {
                Native.OS.LogException(exception);
            }
        }

        private void Use(string file)
        {
            if (_isGitFound)
                return;

            var pref = ViewModels.Preferences.Instance;

            // The saved path may be the same as before Git was removed. Reset it, so that the version is read again.
            pref.GitInstallPath = null;
            if (!string.IsNullOrEmpty(file) && File.Exists(file))
                pref.GitInstallPath = file;

            // The version is empty if the file can not be started.
            if (!pref.IsGitConfigured() || string.IsNullOrEmpty(Native.OS.GitVersionString))
            {
                pref.GitInstallPath = null;
                NotFound.IsVisible = true;
                return;
            }

            _isGitFound = true;
            pref.Save();
            GitFound?.Invoke();
            Close();
        }

        private bool _isGitFound = false;
    }
}
