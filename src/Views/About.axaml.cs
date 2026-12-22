using System;
using System.Reflection;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class About : ChromelessWindow
    {
        public About()
        {
            CloseOnESC = true;
            InitializeComponent();

            var assembly = Assembly.GetExecutingAssembly();
            var meta = assembly.GetCustomAttributes<AssemblyMetadataAttribute>();
            foreach (var attr in meta)
            {
                if (attr.Key.Equals("BuildDate", StringComparison.OrdinalIgnoreCase) && DateTime.TryParse(attr.Value, out var date))
                {
                    TxtReleaseDate.Text = App.Text("About.ReleaseDate", Models.DateTimeFormat.Format(date, true));
                }
            }

            TxtVersion.Text = $"v{assembly.GetName().Version}";

            var copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>();
            if (copyright != null)
                TxtCopyright.Text = copyright.Copyright;
        }

        // The build date is shown until the date of the release is received.
        protected override async void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            if (await Models.Updater.QueryReleaseDateAsync(ver) is { } date)
                TxtReleaseDate.Text = App.Text("About.ReleaseDate", Models.DateTimeFormat.Format(date, true));
        }

        private void OnVisitReleaseNotes(object _, RoutedEventArgs e)
        {
            Native.OS.OpenBrowser(Models.Updater.ReleasesUrl);
            e.Handled = true;
        }

        private void OnVisitFork(object _, PointerPressedEventArgs e)
        {
            Native.OS.OpenBrowser(Models.Updater.RepositoryUrl);
            e.Handled = true;
        }
    }
}
