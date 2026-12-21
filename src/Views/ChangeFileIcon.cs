using System.IO;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace SourceGit.Views
{
    /// <summary>
    ///     Shows the system icon of a changed file. Takes no space on platforms where such icons are not supported.
    /// </summary>
    public class ChangeFileIcon : Control
    {
        public static readonly DirectProperty<ChangeFileIcon, Models.Change> ChangeProperty =
            AvaloniaProperty.RegisterDirect<ChangeFileIcon, Models.Change>(
                nameof(Change),
                static o => o.Change,
                static (o, v) => o.Change = v);

        public Models.Change Change
        {
            get => _change;
            set => SetAndRaise(ChangeProperty, ref _change, value);
        }

        public static readonly DirectProperty<ChangeFileIcon, string> WorkingDirectoryProperty =
            AvaloniaProperty.RegisterDirect<ChangeFileIcon, string>(
                nameof(WorkingDirectory),
                static o => o.WorkingDirectory,
                static (o, v) => o.WorkingDirectory = v);

        /// <summary>
        ///     Root of the working tree. If it is not set, only the type of the file is used to choose the icon.
        /// </summary>
        public string WorkingDirectory
        {
            get => _workingDirectory;
            set => SetAndRaise(WorkingDirectoryProperty, ref _workingDirectory, value);
        }

        public ChangeFileIcon()
        {
            RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        }

        public override void Render(DrawingContext context)
        {
            if (_icon != null)
                context.DrawImage(_icon, new Rect(_icon.Size), new Rect(SPACING, 0, SIZE, SIZE));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return Native.FileIcon.IsSupported ? new Size(SIZE + SPACING, SIZE) : default;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ChangeProperty || change.Property == WorkingDirectoryProperty)
                UpdateIcon();
        }

        private async void UpdateIcon()
        {
            var version = ++_version;
            var path = _change?.Path;
            if (string.IsNullOrEmpty(path) || !Native.FileIcon.IsSupported)
            {
                SetIcon(null);
                return;
            }

            var fullpath = string.IsNullOrEmpty(_workingDirectory) ? null : Native.OS.GetAbsPath(_workingDirectory, path);

            // Submodules and nested repositories are reported as changes too.
            var isFolder = path.EndsWith('/') ||
                (fullpath != null && Path.GetExtension(path).Length == 0 && Directory.Exists(fullpath));

            SetIcon(Native.FileIcon.GetByType(path, isFolder));

            if (isFolder || fullpath == null || !Native.FileIcon.HasOwnIcon(path))
                return;

            var own = await Native.FileIcon.GetOwnAsync(fullpath);
            if (own != null && version == _version)
                SetIcon(own);
        }

        private void SetIcon(Bitmap icon)
        {
            if (_icon != icon)
            {
                _icon = icon;
                InvalidateVisual();
            }
        }

        private const double SIZE = 16;
        private const double SPACING = 4;

        private Models.Change _change = null;
        private string _workingDirectory = null;
        private Bitmap _icon = null;
        private int _version = 0;
    }
}
