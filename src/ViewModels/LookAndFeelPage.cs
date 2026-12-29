using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Look and feel page of preferences.
    /// </summary>
    public class LookAndFeelPage : ObservableObject
    {
        public string WindowTitlePrefix
        {
            get => Preferences.Instance.WindowTitlePrefix;
            set
            {
                Preferences.Instance.WindowTitlePrefix = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        public bool UseDefaultAccentColor
        {
            get => Preferences.Instance.AccentColor == 0;
            set
            {
                if (value != UseDefaultAccentColor)
                    SetAccentColor(value ? 0 : Models.AccentColor.Default);
            }
        }

        public uint AccentColor
        {
            get => UseDefaultAccentColor ? Models.AccentColor.Default : Preferences.Instance.AccentColor;
            set
            {
                if (value != AccentColor)
                    SetAccentColor(value);
            }
        }

        public uint MediumSizeColor
        {
            get => Preferences.Instance.MediumSizeColor is var color and not 0 ? color : Models.RepositorySizeColors.DefaultMedium(IsDark);
            set
            {
                if (value != MediumSizeColor)
                {
                    Preferences.Instance.MediumSizeColor = value;
                    OnPropertyChanged();
                }
            }
        }

        public uint LargeSizeColor
        {
            get => Preferences.Instance.LargeSizeColor is var color and not 0 ? color : Models.RepositorySizeColors.DefaultLarge(IsDark);
            set
            {
                if (value != LargeSizeColor)
                {
                    Preferences.Instance.LargeSizeColor = value;
                    OnPropertyChanged();
                }
            }
        }

        private static bool IsDark => Application.Current?.ActualThemeVariant == ThemeVariant.Dark;

        public void ResetSizeColors()
        {
            Preferences.Instance.MediumSizeThreshold = Models.RepositorySizeColors.DefaultMediumThreshold;
            Preferences.Instance.LargeSizeThreshold = Models.RepositorySizeColors.DefaultLargeThreshold;
            Preferences.Instance.MediumSizeColor = 0;
            Preferences.Instance.LargeSizeColor = 0;
            RefreshSizeColors();
        }

        /// <summary>
        ///     Default colors are different in light and dark themes.
        /// </summary>
        public void RefreshSizeColors()
        {
            OnPropertyChanged(nameof(MediumSizeColor));
            OnPropertyChanged(nameof(LargeSizeColor));
        }

        private void SetAccentColor(uint value)
        {
            Preferences.Instance.AccentColor = value;
            OnPropertyChanged(nameof(AccentColor));
            OnPropertyChanged(nameof(UseDefaultAccentColor));
        }
    }
}
