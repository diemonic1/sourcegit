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
                    SetAccentColor(value ? 0 : Models.AccentColor.GetSystem());
            }
        }

        public uint AccentColor
        {
            get => UseDefaultAccentColor ? Models.AccentColor.GetSystem() : Preferences.Instance.AccentColor;
            set
            {
                if (value != AccentColor)
                    SetAccentColor(value);
            }
        }

        private void SetAccentColor(uint value)
        {
            Preferences.Instance.AccentColor = value;
            OnPropertyChanged(nameof(AccentColor));
            OnPropertyChanged(nameof(UseDefaultAccentColor));
        }
    }
}
