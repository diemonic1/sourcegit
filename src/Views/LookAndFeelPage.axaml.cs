using Avalonia.Controls;

namespace SourceGit.Views
{
    public partial class LookAndFeelPage : UserControl
    {
        public LookAndFeelPage()
        {
            DataContext = new ViewModels.LookAndFeelPage();
            InitializeComponent();
        }
    }
}
