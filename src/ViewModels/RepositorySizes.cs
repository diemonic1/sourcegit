using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Measures repositories shown on the welcome page, one by one to keep the disk usable for other tasks.
    /// </summary>
    public static class RepositorySizes
    {
        /// <summary>
        ///     Measures new repositories and those which were measured long ago. Does nothing if sizes are hidden.
        /// </summary>
        public static async Task UpdateAsync()
        {
            // New and outdated repositories are picked up by the running loop.
            if (_isRunning)
                return;

            _isRunning = true;
            try
            {
                while (Preferences.Instance.ShowRepositorySizes && FindNext(Preferences.Instance.RepositoryNodes) is { } node)
                    await MeasureAsync(node);
            }
            finally
            {
                _isRunning = false;
            }
        }

        /// <summary>
        ///     Measures the repository, or all repositories of the group, even if it was done a moment ago.
        /// </summary>
        public static void Refresh(RepositoryNode node)
        {
            MarkOutdated(node);
            _ = UpdateAsync();
        }

        /// <summary>
        ///     Measures all repositories, even those which were measured a moment ago.
        /// </summary>
        public static void RefreshAll()
        {
            foreach (var node in Preferences.Instance.RepositoryNodes)
                MarkOutdated(node);
            _ = UpdateAsync();
        }

        public static void Cancel()
        {
            _cancellation.Cancel();
            _cancellation = new CancellationTokenSource();
        }

        public static string BuildTip(RepositoryNode node)
        {
            if (node.Size is not { } size)
                return App.Text("Welcome.Size.Measuring");

            var lines = new List<string>()
            {
                App.Text("Welcome.Size", Converters.RepositorySizeConverters.Format(size.Total)),
                App.Text("Welcome.Size.WorkingCopy", Converters.RepositorySizeConverters.Format(size.WorkingCopy), size.WorkingCopyFiles.ToString("N0")),
                App.Text("Welcome.Size.History", Converters.RepositorySizeConverters.Format(size.History)),
            };

            if (size.LFS > 0)
                lines.Add(App.Text("Welcome.Size.LFS", Converters.RepositorySizeConverters.Format(size.LFS)));

            return string.Join('\n', lines);
        }

        private static async Task MeasureAsync(RepositoryNode node)
        {
            var token = _cancellation.Token;
            var path = node.Id;

            try
            {
                var size = await Task.Run(() => Models.RepositorySize.Measure(path, token), token);
                if (path.Equals(node.Id, StringComparison.Ordinal))
                    node.Size = size;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
                // The folder may be unavailable. The last known size is kept.
            }

            node.SizeTime = DateTime.Now;
        }

        private static RepositoryNode FindNext(List<RepositoryNode> nodes)
        {
            RepositoryNode outdated = null;
            foreach (var node in nodes)
            {
                var found = node.IsRepository ? node : FindNext(node.SubNodes);
                if (found == null || found.IsInvalid || DateTime.Now - found.SizeTime < _lifetime)
                    continue;

                // Repositories without any size go first.
                if (found.Size == null)
                    return found;

                outdated ??= found;
            }

            return outdated;
        }

        private static void MarkOutdated(RepositoryNode node)
        {
            node.SizeTime = default;
            foreach (var sub in node.SubNodes)
                MarkOutdated(sub);
        }

        private static readonly TimeSpan _lifetime = TimeSpan.FromMinutes(10);
        private static bool _isRunning = false;
        private static CancellationTokenSource _cancellation = new();
    }
}
