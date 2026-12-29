using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using Avalonia.Threading;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Watches whether known and opened repositories are still in their folders.
    ///     Polling is used, because `FileSystemWatcher` does not notify when the watched folder itself is moved.
    /// </summary>
    public class RepositoryMonitor
    {
        public RepositoryMonitor(Launcher launcher)
        {
            _launcher = launcher;
            _timer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => Check());
            _timer.Start();
            Dispatcher.UIThread.Post(Check);
        }

        private async void Check()
        {
            // The previous check may be slow because of network drives.
            if (_isChecking)
                return;

            _isChecking = true;

            try
            {
                var items = new List<Item>();
                var added = new HashSet<RepositoryNode>();
                Collect(items, added, Preferences.Instance.RepositoryNodes);
                foreach (var page in _launcher.Pages)
                {
                    if (page.Node.IsRepository && added.Add(page.Node))
                        items.Add(new Item(page.Node));
                }

                await Task.Run(() =>
                {
                    foreach (var item in items)
                        item.Check();
                });

                Apply(items);
            }
            catch (Exception e)
            {
                Native.OS.LogException(e);
            }
            finally
            {
                _isChecking = false;
            }
        }

        private void Apply(List<Item> items)
        {
            // Repositories are not touched while something is running (they may be cloned again right now).
            var busy = new HashSet<RepositoryNode>();
            foreach (var page in _launcher.Pages)
            {
                if (!page.CanCreatePopup())
                    busy.Add(page.Node);
            }

            var needSave = false;
            var isRemoteChanged = false;
            foreach (var item in items)
            {
                var node = item.Node;
                if (busy.Contains(node) || !node.Id.Equals(item.Path, StringComparison.Ordinal))
                    continue;

                if (item.RemoteURL != null)
                {
                    node.ConfigTime = item.ConfigTime;
                    if (!item.RemoteURL.Equals(node.RemoteURL, StringComparison.Ordinal))
                    {
                        node.RemoteURL = item.RemoteURL;
                        isRemoteChanged = true;
                        needSave |= !node.IsUnmanaged;
                    }
                }

                if (node.IsInvalid == item.Exists)
                {
                    node.IsInvalid = !item.Exists;

                    if (!item.Exists)
                    {
                        node.Status = null;
                        Welcome.Instance.RefreshHasLocalChanges();
                    }
                    else if (Preferences.Instance.CheckRepositoryStatusOnWelcome)
                    {
                        _ = node.UpdateStatusAsync(true, null);
                    }
                }

                foreach (var page in _launcher.Pages)
                {
                    if (page.Node != node)
                        continue;

                    if (!item.Exists)
                        _launcher.ShowMissingRepository(page);
                    else
                        _launcher.RestoreRepository(page);
                }
            }

            if (needSave)
                Preferences.Instance.Save();

            if (isRemoteChanged)
                _ = RepositoryVisibilities.UpdateAsync();
        }

        private static void Collect(List<Item> outs, HashSet<RepositoryNode> added, List<RepositoryNode> nodes)
        {
            foreach (var node in nodes)
            {
                if (!node.IsRepository)
                    Collect(outs, added, node.SubNodes);
                else if (added.Add(node))
                    outs.Add(new Item(node));
            }
        }

        private class Item(RepositoryNode node)
        {
            public RepositoryNode Node { get; } = node;
            public string Path { get; } = node.Id;
            public bool Exists { get; private set; }
            public DateTime ConfigTime { get; private set; } = node.ConfigTime;

            // Not null only if git config was changed since the last check.
            public string RemoteURL { get; private set; }

            public void Check()
            {
                Exists = Models.RepositoryLocation.Exists(Path);
                if (!Exists)
                    return;

                try
                {
                    var config = Models.RepositoryLocation.FindConfig(Path);
                    if (config == null)
                        return;

                    var time = File.GetLastWriteTimeUtc(config);
                    if (time == ConfigTime)
                        return;

                    RemoteURL = Models.RepositoryLocation.ReadRemoteURL(config);
                    ConfigTime = time;
                }
                catch
                {
                    // The file may be locked by git. It will be read next time.
                }
            }
        }

        private readonly Launcher _launcher;
        private readonly DispatcherTimer _timer;
        private bool _isChecking = false;
    }
}
