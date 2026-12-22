using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace SourceGit
{
    public partial class App
    {
        /// <summary>
        ///     Shown instead of the launcher if there is no Git on this computer. The launcher is created only after Git
        ///     is found, so saved tabs are not opened (and lost) without it.
        /// </summary>
        private void OpenGitMissing(IClassicDesktopStyleApplicationLifetime desktop, string startupRepo)
        {
            var window = new Views.GitMissing();
            window.GitFound += () =>
            {
                OpenLauncher(desktop, startupRepo);
                desktop.MainWindow!.Show();
            };

            desktop.MainWindow = window;
        }

        private void OpenLauncher(IClassicDesktopStyleApplicationLifetime desktop, string startupRepo)
        {
            _launcher = new ViewModels.Launcher(startupRepo);
            desktop.MainWindow = new Views.Launcher() { DataContext = _launcher };
        }

        private static void BringGitMissingToTop(Window window)
        {
            if (window is not Views.GitMissing)
                return;

            if (window.WindowState == WindowState.Minimized)
                window.WindowState = WindowState.Normal;
            window.Activate();
        }
    }
}
