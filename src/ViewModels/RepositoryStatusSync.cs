using System.ComponentModel;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Shows changes made in opened repositories on the welcome page without waiting for its own check.
    /// </summary>
    public static class RepositoryStatusSync
    {
        /// <summary>
        ///     Updates the status right after the logged command (commit, push, fetch...) is finished.
        /// </summary>
        public static void Watch(string repo, CommandLog log)
        {
            log.PropertyChanged += OnLogChanged;

            void OnLogChanged(object sender, PropertyChangedEventArgs e)
            {
                if (e.PropertyName != nameof(CommandLog.IsComplete))
                    return;

                log.PropertyChanged -= OnLogChanged;
                Update(repo, true);
            }
        }

        /// <summary>
        ///     Branches or local changes of an opened repository were read again. This happens on every change of its
        ///     files, so git is started only if the welcome page is visible. Otherwise it is done when the page is opened.
        /// </summary>
        public static void OnRepositoryRefreshed(string repo)
        {
            Update(repo, App.GetLauncher()?.ActivePage is { Data: Welcome });
        }

        public static void RefreshOutdated()
        {
            foreach (var node in Preferences.Instance.RepositoryNodes)
                node.RefreshOutdatedStatus();
        }

        private static void Update(string repo, bool now)
        {
            var node = Preferences.Instance.FindNode(repo);
            if (node == null)
                return;

            if (now && Preferences.Instance.CheckRepositoryStatusOnWelcome)
                _ = node.RefreshStatusAsync();
            else
                node.MarkStatusOutdated();
        }
    }
}
