using Avalonia.Controls;

namespace SourceGit.Views
{
    public partial class ButtonsAndMenusPage : UserControl
    {
        public ButtonsAndMenusPage()
        {
            InitializeComponent();
            Targets.SelectedIndex = 0;
        }

        private void OnTargetChanged(object sender, SelectionChangedEventArgs e)
        {
            var preferences = ViewModels.Preferences.Instance;
            Editor.Layout = Targets.SelectedIndex switch
            {
                1 => preferences.LocalBranchMenu,
                2 => preferences.RemoteBranchMenu,
                3 => preferences.CommitMenu,
                _ => preferences.RepositoryToolbar,
            };
        }
    }
}
