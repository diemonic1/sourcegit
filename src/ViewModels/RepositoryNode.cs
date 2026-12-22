using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class RepositoryNodeMinimalInfo
    {
        public string FriendlyName { get; set; } = string.Empty;
        public int Bookmark { get; set; } = 0;
    }

    public class RepositoryNode : ObservableObject
    {
        public string Id
        {
            get => _id;
            set
            {
                var normalized = value.Replace('\\', '/').TrimEnd('/');
                SetProperty(ref _id, normalized);
            }
        }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public int Bookmark
        {
            get => _bookmark;
            set
            {
                if (SetProperty(ref _bookmark, value))
                    OnPropertyChanged(nameof(IsFolderIconVisible));
            }
        }

        // Replaces the bookmark icon. It is only stored in preferences of this app.
        public string Emoji
        {
            get => _emoji;
            set
            {
                if (SetProperty(ref _emoji, value ?? string.Empty))
                    OnPropertyChanged(nameof(IsFolderIconVisible));
            }
        }

        // Name of the icon in `Models.RepositoryIcon`. Replaces both the bookmark and the emoji.
        public string Icon
        {
            get => _icon;
            set
            {
                if (SetProperty(ref _icon, value ?? string.Empty))
                    OnPropertyChanged(nameof(IsFolderIconVisible));
            }
        }

        // Groups use the folder icon until another bookmark, an emoji or a custom icon is selected.
        [JsonIgnore]
        public bool IsFolderIconVisible => !_isRepository && _bookmark == 0 && string.IsNullOrEmpty(_emoji) && string.IsNullOrEmpty(_icon);

        public bool IsRepository
        {
            get => _isRepository;
            set
            {
                if (SetProperty(ref _isRepository, value))
                    OnPropertyChanged(nameof(IsFolderIconVisible));
            }
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetProperty(ref _isExpanded, value);
        }

        // Column of the welcome page: 0 - left, 1 - right. Only used by root nodes.
        public int Column
        {
            get;
            set;
        } = 0;

        [JsonIgnore]
        public bool IsVisible
        {
            get => _isVisible;
            set => SetProperty(ref _isVisible, value);
        }

        // The repository is not found in its folder. Updated by `RepositoryMonitor`.
        [JsonIgnore]
        public bool IsInvalid
        {
            get => _isInvalid;
            set => SetProperty(ref _isInvalid, value);
        }

        // Address of the remote repository. It is needed to clone a lost repository again.
        public string RemoteURL
        {
            get => _remoteURL;
            set
            {
                if (SetProperty(ref _remoteURL, value ?? string.Empty))
                    OnPropertyChanged(nameof(AccountUser));
            }
        }

        // GitHub account selected for this repository. Null for the default account.
        [JsonIgnore]
        public Models.User AccountUser => Models.GitHubAccount.ToUser(Models.GitHubAccount.GetLogin(_remoteURL));

        // Time of git config from which `RemoteURL` was read.
        [JsonIgnore]
        public DateTime ConfigTime
        {
            get;
            set;
        }

        [JsonIgnore]
        public bool IsUnmanaged
        {
            get;
            set;
        } = false;

        [JsonIgnore]
        public int Depth
        {
            get;
            set;
        } = 0;

        [JsonIgnore]
        public bool HasSubNodes
        {
            get => _hasSubNodes;
            set => SetProperty(ref _hasSubNodes, value);
        }

        public Models.RepositoryStatus Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        // For groups: at least one repository inside has local changes.
        [JsonIgnore]
        public bool HasLocalChanges
        {
            get => _hasLocalChanges;
            private set => SetProperty(ref _hasLocalChanges, value);
        }

        public List<RepositoryNode> SubNodes
        {
            get;
            set;
        } = [];

        public void Open()
        {
            if (!_isRepository)
            {
                foreach (var subNode in SubNodes)
                {
                    if (!subNode.IsInvalid)
                        subNode.Open();
                }
            }
            else
            {
                App.GetLauncher().OpenRepositoryInTab(this, null);
            }
        }

        public void Edit()
        {
            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new EditRepositoryNode(this);
        }

        public void AddSubFolder()
        {
            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new CreateGroup(this);
        }

        public void Move()
        {
            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new MoveRepositoryNode(this);
        }

        public void OpenInFileManager()
        {
            if (_isRepository && Directory.Exists(_id))
                Native.OS.OpenInFileManager(_id);
        }

        public void OpenTerminal()
        {
            if (_isRepository && Directory.Exists(_id))
                Native.OS.OpenTerminal(_id);
        }

        public void Delete()
        {
            var activePage = App.GetLauncher().ActivePage;
            if (activePage != null && activePage.CanCreatePopup())
                activePage.Popup = new DeleteRepositoryNode(this);
        }

        public async Task UpdateStatusAsync(bool force, CancellationToken? token)
        {
            if (token is { IsCancellationRequested: true })
                return;

            if (!_isRepository)
            {
                Status = null;

                if (SubNodes.Count > 0)
                {
                    // avoid collection was modified while enumerating.
                    var nodes = new List<RepositoryNode>();
                    nodes.AddRange(SubNodes);

                    foreach (var node in nodes)
                        await node.UpdateStatusAsync(force, token);
                }

                return;
            }

            if (!Directory.Exists(_id))
            {
                _lastUpdateStatus = DateTime.Now;
                Status = null;
                Welcome.Instance.RefreshHasLocalChanges();
                return;
            }

            if (!force)
            {
                var passed = DateTime.Now - _lastUpdateStatus;
                if (passed.TotalSeconds < 10.0)
                    return;
            }

            _lastUpdateStatus = DateTime.Now;
            Status = await new Commands.QueryRepositoryStatus(_id).GetResultAsync();
            Welcome.Instance.RefreshHasLocalChanges();
        }

        public bool RefreshHasLocalChanges()
        {
            var changed = _isRepository && _status is { HasLocalChanges: true };
            foreach (var node in SubNodes)
                changed |= node.RefreshHasLocalChanges();

            HasLocalChanges = changed;
            return changed;
        }

        /// <summary>
        ///     Looks for an icon inside a repository that was just added. Anything selected by the user is kept.
        /// </summary>
        public async Task FindDefaultIconAsync()
        {
            // Many repositories can be added at once by scanning.
            await _iconSearchLimit.WaitAsync();

            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var token = timeout.Token;
                var icon = await Task.Run(() => Models.RepositoryIcon.Find(_id, token));
                if (icon == null || _bookmark != 0 || _emoji.Length > 0 || _icon.Length > 0)
                    return;

                // It may be removed while searching.
                if (Preferences.Instance.FindNode(_id) != this)
                    return;

                Icon = Models.RepositoryIcon.Save(icon);
                Preferences.Instance.Save();
            }
            catch
            {
                // The default bookmark is used without an icon.
            }
            finally
            {
                _iconSearchLimit.Release();
            }
        }

        public void LoadMinimalInfo(string gitDir)
        {
            var savedTo = Path.Combine(gitDir, "sourcegit.node");
            if (!File.Exists(savedTo))
                return;

            try
            {
                var minimalInfo = JsonSerializer.Deserialize(File.ReadAllText(savedTo), JsonCodeGen.Default.RepositoryNodeMinimalInfo);
                if (!string.IsNullOrEmpty(minimalInfo.FriendlyName))
                    Name = minimalInfo.FriendlyName;
                Bookmark = minimalInfo.Bookmark;
            }
            catch
            {
                // Ignore any error and just use default values.
            }
        }

        public void SaveMinimalInfo(string gitDir)
        {
            if (!Directory.Exists(gitDir))
                return;

            var savedTo = Path.Combine(gitDir, "sourcegit.node");
            var minimalInfo = new RepositoryNodeMinimalInfo
            {
                FriendlyName = Name,
                Bookmark = Bookmark
            };

            try
            {
                File.WriteAllText(savedTo, JsonSerializer.Serialize(minimalInfo, JsonCodeGen.Default.RepositoryNodeMinimalInfo));
            }
            catch
            {
                // Ignore any error (e.g. the repository directory was removed while the tab was open).
            }
        }

        private static readonly SemaphoreSlim _iconSearchLimit = new(2);

        private string _id = string.Empty;
        private string _name = string.Empty;
        private string _remoteURL = string.Empty;
        private bool _isRepository = false;
        private int _bookmark = 0;
        private string _emoji = string.Empty;
        private string _icon = string.Empty;
        private bool _isExpanded = false;
        private bool _isVisible = true;
        private bool _isInvalid = false;
        private bool _hasSubNodes = false;
        private bool _hasLocalChanges = false;
        private Models.RepositoryStatus _status = null;
        private DateTime _lastUpdateStatus = DateTime.UnixEpoch.ToLocalTime();
    }
}
