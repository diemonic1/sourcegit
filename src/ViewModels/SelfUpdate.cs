using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class SelfUpdate : ObservableObject
    {
        public object Data
        {
            get => _data;
            set => SetProperty(ref _data, value);
        }

        public bool IsInstalling
        {
            get => _isInstalling;
            private set => SetProperty(ref _isInstalling, value);
        }

        public double Progress
        {
            get => _progress;
            private set => SetProperty(ref _progress, value);
        }

        public string Error
        {
            get => _error;
            private set => SetProperty(ref _error, value);
        }

        /// <summary>
        ///     Returns true if the new version has been started and this one must be closed.
        /// </summary>
        public async Task<bool> InstallAsync()
        {
            if (_isInstalling || _data is not Models.Version ver)
                return false;

            Error = null;
            if (ver.Package is not { } package)
            {
                Error = App.Text("SelfUpdate.NoPackage");
                return false;
            }

            Progress = 0;
            IsInstalling = true;

            try
            {
                var execFile = Environment.ProcessPath!;
                var file = await Models.Updater.DownloadAsync(
                    package,
                    Path.GetDirectoryName(execFile),
                    v => Dispatcher.UIThread.Post(() => Progress = v),
                    _cancellation.Token);

                _cancellation.Token.ThrowIfCancellationRequested();
                if (HasRunningOperation())
                {
                    Error = App.Text("SelfUpdate.Busy");
                    return false;
                }

                await Task.Run(() => Models.Updater.Install(file, execFile, ver.CurrentVersion, () => Models.Updater.StartNewVersion(execFile)));
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                Error = App.Text("SelfUpdate.NoAccess");
                return false;
            }
            catch (Exception e)
            {
                Error = App.Text("SelfUpdate.InstallFailed", e.Message);
                return false;
            }
            finally
            {
                IsInstalling = false;
            }
        }

        public void Cancel()
        {
            _cancellation.Cancel();
        }

        private static bool HasRunningOperation()
        {
            if (App.GetLauncher() is not { } launcher)
                return false;

            foreach (var page in launcher.Pages)
            {
                if (page.Popup is { InProgress: true })
                    return true;
            }

            return false;
        }

        private readonly CancellationTokenSource _cancellation = new();
        private object _data = null;
        private bool _isInstalling = false;
        private double _progress = 0;
        private string _error = null;
    }
}
