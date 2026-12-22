using System;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

using Avalonia.Media.Imaging;

namespace SourceGit.ViewModels
{
    public class EditRepositoryNode : Popup
    {
        public string Target
        {
            get;
        }

        public bool IsRepository
        {
            get;
        }

        [Required(ErrorMessage = "Name is required!")]
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value, true);
        }

        public int Bookmark
        {
            get => _bookmark;
            set => SetProperty(ref _bookmark, value);
        }

        public string Emoji
        {
            get => _emoji;
            set => SetProperty(ref _emoji, value);
        }

        // Custom icon of the repository. It is stored only after confirmation.
        public Bitmap Icon
        {
            get => _icon;
            private set
            {
                if (SetProperty(ref _icon, value))
                {
                    OnPropertyChanged(nameof(HasIcon));
                    OnPropertyChanged(nameof(CanSelectOther));
                }
            }
        }

        public bool HasIcon => _icon != null;

        // Other images of the repository are offered after searching, even if nothing suitable was found.
        public bool CanSelectOther => IsRepository && (HasIcon || _isSearched);

        public string IconMessage
        {
            get => _iconMessage;
            private set => SetProperty(ref _iconMessage, value);
        }

        public EditRepositoryNode(RepositoryNode node)
        {
            _node = node;
            _name = node.Name;
            _bookmark = node.Bookmark;
            _emoji = node.Emoji;
            _icon = Models.RepositoryIcon.Load(node.Icon);

            Target = node.IsRepository ? node.Id : node.Name;
            IsRepository = node.IsRepository;
        }

        public void FindIcon()
        {
            _isSearched = true;
            OnPropertyChanged(nameof(CanSelectOther));

            _iconTask = ChangeIconAsync(() =>
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                return Models.RepositoryIcon.Find(_node.Id, timeout.Token);
            }, "EditRepositoryNode.Icon.NotFound");
        }

        public void SelectIcon(string file)
        {
            _iconTask = ChangeIconAsync(() => Models.RepositoryIcon.Extract(file), "EditRepositoryNode.Icon.Invalid");
        }

        public void ClearIcon()
        {
            _iconVersion++;
            _isIconChanged = true;
            Icon = null;
            IconMessage = string.Empty;
        }

        public override async Task<bool> Sure()
        {
            // The icon may still be loading.
            await _iconTask;

            bool needSort = _node.Name != _name;
            _node.Name = _name;
            _node.Bookmark = _bookmark;
            _node.Emoji = _emoji;

            if (_isIconChanged)
            {
                var old = _node.Icon;
                try
                {
                    _node.Icon = _icon == null ? string.Empty : Models.RepositoryIcon.Save(_icon);
                }
                catch (Exception e)
                {
                    Models.Notification.Send(null, e.Message, true);
                    return false;
                }

                Preferences.Instance.Save();
                Models.RepositoryIcon.Delete(old);
            }

            if (needSort)
            {
                Preferences.Instance.SortByRenamedNode(_node);
                Welcome.Instance.Refresh();
            }

            return true;
        }

        private async Task ChangeIconAsync(Func<Bitmap> load, string failure)
        {
            var version = ++_iconVersion;
            IconMessage = App.Text("EditRepositoryNode.Icon.Loading");

            var icon = await Task.Run(load);
            if (version != _iconVersion)
                return;

            if (icon == null)
            {
                IconMessage = App.Text(failure);
                return;
            }

            _isIconChanged = true;
            Icon = icon;
            IconMessage = string.Empty;
        }

        private RepositoryNode _node = null;
        private string _name = null;
        private int _bookmark = 0;
        private string _emoji = string.Empty;
        private Bitmap _icon = null;
        private string _iconMessage = string.Empty;
        private bool _isIconChanged = false;
        private bool _isSearched = false;
        private int _iconVersion = 0;
        private Task _iconTask = Task.CompletedTask;
    }
}
