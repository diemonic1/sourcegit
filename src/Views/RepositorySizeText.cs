using System;
using System.ComponentModel;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace SourceGit.Views
{
    /// <summary>
    ///     Size of a repository. Its color depends on thresholds from preferences.
    /// </summary>
    public class RepositorySizeText : TextBlock
    {
        public static readonly StyledProperty<Models.RepositorySize> SizeProperty =
            AvaloniaProperty.Register<RepositorySizeText, Models.RepositorySize>(nameof(Size));

        public Models.RepositorySize Size
        {
            get => GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        protected override Type StyleKeyOverride => typeof(TextBlock);

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ViewModels.Preferences.Instance.PropertyChanged += OnPreferencesChanged;
            UpdateColor();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            ViewModels.Preferences.Instance.PropertyChanged -= OnPreferencesChanged;
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == SizeProperty || change.Property.Name == nameof(ActualThemeVariant))
                UpdateColor();
        }

        private void OnPreferencesChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(ViewModels.Preferences.MediumSizeThreshold)
                or nameof(ViewModels.Preferences.LargeSizeThreshold)
                or nameof(ViewModels.Preferences.MediumSizeColor)
                or nameof(ViewModels.Preferences.LargeSizeColor))
                UpdateColor();
        }

        private void UpdateColor()
        {
            var pref = ViewModels.Preferences.Instance;
            var isDark = ActualThemeVariant == ThemeVariant.Dark;
            var megabytes = (Size?.Total ?? 0) / (1024.0 * 1024.0);

            if (megabytes >= pref.LargeSizeThreshold)
                SetColor(pref.LargeSizeColor, Models.RepositorySizeColors.DefaultLarge(isDark));
            else if (megabytes >= pref.MediumSizeThreshold)
                SetColor(pref.MediumSizeColor, Models.RepositorySizeColors.DefaultMedium(isDark));
            else
                ClearValue(ForegroundProperty); // The usual color comes from styles.
        }

        private void SetColor(uint color, uint defaultColor)
        {
            Foreground = new SolidColorBrush(Color.FromUInt32(color == 0 ? defaultColor : color));
        }
    }
}
