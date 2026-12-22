using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace SourceGit.Views
{
    /// <summary>
    ///     Thin line that shows `ViewModels.TitleProgress`. It is empty when there is no progress.
    /// </summary>
    public class TitleProgressBar : Control
    {
        public static readonly StyledProperty<ViewModels.TitleProgress> ProgressProperty =
            AvaloniaProperty.Register<TitleProgressBar, ViewModels.TitleProgress>(nameof(Progress));

        public ViewModels.TitleProgress Progress
        {
            get => GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public static readonly StyledProperty<IBrush> TrackProperty =
            AvaloniaProperty.Register<TitleProgressBar, IBrush>(nameof(Track));

        public IBrush Track
        {
            get => GetValue(TrackProperty);
            set => SetValue(TrackProperty, value);
        }

        public static readonly StyledProperty<IBrush> FillProperty =
            AvaloniaProperty.Register<TitleProgressBar, IBrush>(nameof(Fill));

        public IBrush Fill
        {
            get => GetValue(FillProperty);
            set => SetValue(FillProperty, value);
        }

        static TitleProgressBar()
        {
            AffectsRender<TitleProgressBar>(ProgressProperty, TrackProperty, FillProperty);
        }

        public TitleProgressBar()
        {
            _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(30), DispatcherPriority.Render, OnTick);
            _timer.Stop();
        }

        public override void Render(DrawingContext context)
        {
            if (!_timer.IsEnabled)
                return;

            var radius = Bounds.Height * 0.5;
            var rect = new Rect(Bounds.Size);
            using (context.PushOpacity(0.25))
                context.DrawRectangle(Track, null, rect, radius, radius);

            using (context.PushClip(new RoundedRect(rect, radius)))
                context.DrawRectangle(Fill, null, rect.WithWidth(rect.Width * _shown), radius, radius);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ProgressProperty)
                Update(change.OldValue as ViewModels.TitleProgress, change.NewValue as ViewModels.TitleProgress);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Update(null, Progress);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            _timer.Stop();
            base.OnDetachedFromVisualTree(e);
        }

        private void Update(ViewModels.TitleProgress old, ViewModels.TitleProgress current)
        {
            if (current != null)
            {
                _finishedTicks = -1;
                _shown = current.Value;
                _timer.Start();
            }
            else if (old is { IsSucceeded: true } && _timer.IsEnabled)
            {
                // Fill the line to the end before hiding it.
                _finishedTicks = 0;
            }
            else
            {
                _timer.Stop();
            }

            InvalidateVisual();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_finishedTicks >= 0 && ++_finishedTicks > 15)
                _timer.Stop();

            _shown += ((Progress?.Value ?? 1) - _shown) * 0.3;
            InvalidateVisual();
        }

        private readonly DispatcherTimer _timer;
        private double _shown = 0;
        private int _finishedTicks = -1;
    }
}
