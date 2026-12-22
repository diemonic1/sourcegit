using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using AvaloniaEdit.TextMate;

namespace SourceGit.Views
{
    public class UpdateInfoView : TextEditor
    {
        protected override Type StyleKeyOverride => typeof(TextEditor);

        public UpdateInfoView() : base(new TextArea(), new TextDocument())
        {
            IsReadOnly = true;
            ShowLineNumbers = false;
            WordWrap = true;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;

            TextArea.TextView.Margin = new Thickness(4, 0);
            TextArea.TextView.Options.EnableHyperlinks = false;
            TextArea.TextView.Options.EnableEmailHyperlinks = false;
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);

            if (_textMate == null)
            {
                _textMate = Models.TextMateHelper.CreateForEditor(this);
                Models.TextMateHelper.SetGrammarByFileName(_textMate, "README.md");
            }
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            base.OnUnloaded(e);

            if (_textMate != null)
            {
                _textMate.Dispose();
                _textMate = null;
            }

            GC.Collect();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (DataContext is Models.Version ver)
                Text = ver.Body;
        }

        private TextMate.Installation _textMate = null;
    }

    public partial class SelfUpdate : ChromelessWindow
    {
        public SelfUpdate()
        {
            CloseOnESC = true;
            InitializeComponent();
        }

        private void CloseWindow(object _1, RoutedEventArgs _2)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            (DataContext as ViewModels.SelfUpdate)?.Cancel();
        }

        private async void Install(object _, RoutedEventArgs e)
        {
            e.Handled = true;

            if (DataContext is not ViewModels.SelfUpdate vm)
                return;

            if (!Models.Updater.CanInstall)
            {
                OpenReleasePage();
                Close();
                return;
            }

            var owner = Owner as Window;
            if (!await vm.InstallAsync())
                return;

            // The new version waits until this one exits.
            Close();
            if (owner != null)
                owner.Close();
            else
                App.Quit(0);
        }

        private void OpenReleasePage(object _, PointerPressedEventArgs e)
        {
            OpenReleasePage();
            e.Handled = true;
        }

        private void OpenReleasePage()
        {
            var url = (DataContext as ViewModels.SelfUpdate)?.Data is Models.Version { PageUrl: { Length: > 0 } page } ? page : Models.Updater.ReleasesUrl;
            Native.OS.OpenBrowser(url);
        }
    }
}
