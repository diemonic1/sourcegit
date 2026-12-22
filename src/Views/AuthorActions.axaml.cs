using System.ComponentModel;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    /// <summary>
    ///     Buttons next to an author or a committer. They are visible only near the list of commits.
    /// </summary>
    public partial class AuthorActions : UserControl
    {
        public static readonly StyledProperty<Models.User> UserProperty =
            AvaloniaProperty.Register<AuthorActions, Models.User>(nameof(User));

        public Models.User User
        {
            get => GetValue(UserProperty);
            set => SetValue(UserProperty, value);
        }

        public static readonly StyledProperty<bool> IsCommitterProperty =
            AvaloniaProperty.Register<AuthorActions, bool>(nameof(IsCommitter));

        public bool IsCommitter
        {
            get => GetValue(IsCommitterProperty);
            set => SetValue(IsCommitterProperty, value);
        }

        public AuthorActions()
        {
            IsVisible = false;
            InitializeComponent();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            _histories = this.FindAncestorOfType<Histories>()?.DataContext as ViewModels.Histories;
            if (_histories != null)
                _histories.PropertyChanged += OnHistoriesPropertyChanged;

            UpdateState();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            if (_histories != null)
                _histories.PropertyChanged -= OnHistoriesPropertyChanged;

            _histories = null;
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == UserProperty || change.Property == IsCommitterProperty)
                UpdateState();
        }

        private void OnHistoriesPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(ViewModels.Histories.FilteredUser) or ViewModels.Histories.AuthorMarksChanged)
                UpdateState();
        }

        private void UpdateState()
        {
            // It may be called before `InitializeComponent`.
            if (FilterIcon == null || ColorIcon == null)
                return;

            var user = User;
            IsVisible = _histories != null && user != null;
            if (!IsVisible)
                return;

            FilterButton[!ToolTip.TipProperty] = this.GetResourceObservable(
                IsCommitter ? "Text.CommitDetail.Info.FilterByCommitter" : "Text.CommitDetail.Info.FilterByAuthor").ToBinding();

            if (_histories.IsFilteredBy(user, IsCommitter))
                FilterIcon[!Shape.FillProperty] = this.GetResourceObservable("Brush.Accent").ToBinding();
            else
                FilterIcon.ClearValue(Shape.FillProperty);

            if (_histories.GetAuthorColor(user) is { } color)
                ColorIcon.Fill = new ImmutableSolidColorBrush(color);
            else
                ColorIcon.ClearValue(Shape.FillProperty);
        }

        private void OnToggleFilter(object sender, RoutedEventArgs e)
        {
            if (_histories != null && User is { } user)
                _histories.ToggleUserFilter(user, IsCommitter);

            e.Handled = true;
        }

        private void OnOpenColors(object sender, RoutedEventArgs e)
        {
            if (_histories is { } histories && User is { } user)
            {
                var flyout = new Flyout() { Placement = PlacementMode.Bottom };
                var palette = new AuthorColorPalette(histories.GetAuthorColor(user));
                palette.Selected += color =>
                {
                    histories.SetAuthorColor(user, color);
                    flyout.Hide();
                };

                flyout.Content = palette;
                flyout.ShowAt(ColorButton);
            }

            e.Handled = true;
        }

        private ViewModels.Histories _histories = null;
    }
}
