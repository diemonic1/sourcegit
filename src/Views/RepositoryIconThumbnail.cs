using System.Threading;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace SourceGit.Views
{
    /// <summary>
    ///     Loads the icon from a file in background while the control is visible.
    /// </summary>
    public class RepositoryIconThumbnail : Image
    {
        public static readonly StyledProperty<string> FileProperty =
            AvaloniaProperty.Register<RepositoryIconThumbnail, string>(nameof(File));

        public string File
        {
            get => GetValue(FileProperty);
            set => SetValue(FileProperty, value);
        }

        protected override System.Type StyleKeyOverride => typeof(Image);

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _isAttached = true;
            Update();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _isAttached = false;
            Update();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == FileProperty)
                Update();
        }

        private async void Update()
        {
            var version = ++_version;
            var file = File;
            Source = null;

            if (!_isAttached || string.IsNullOrEmpty(file))
                return;

            await _limit.WaitAsync();
            try
            {
                // Skip the files that were scrolled away while waiting.
                if (version != _version)
                    return;

                Bitmap icon = await Task.Run(() => Models.RepositoryIcon.Extract(file));
                if (version == _version)
                    Source = icon;
            }
            finally
            {
                _limit.Release();
            }
        }

        private static readonly SemaphoreSlim _limit = new(4);

        private bool _isAttached = false;
        private int _version = 0;
    }
}
