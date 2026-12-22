using System;

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    /// <summary>
    ///     A list of all standard emojis with a search box.
    /// </summary>
    public partial class EmojiPicker : UserControl
    {
        public event EventHandler<string> EmojiSelected;

        public EmojiPicker()
        {
            DataContext = new ViewModels.EmojiPicker();
            InitializeComponent();
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            SearchBox.Focus();
        }

        private void OnSelectEmoji(object sender, RoutedEventArgs e)
        {
            if (sender is Button { DataContext: Models.Emoji emoji })
                EmojiSelected?.Invoke(this, emoji.Text);

            e.Handled = true;
        }
    }
}
