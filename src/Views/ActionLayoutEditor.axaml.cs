using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace SourceGit.Views
{
    /// <summary>
    ///     Editor of `ViewModels.ActionLayout`. Items are moved by dragging, changes are applied at once.
    /// </summary>
    public partial class ActionLayoutEditor : UserControl
    {
        public ViewModels.ActionLayout Layout
        {
            get => _layout;
            set
            {
                _layout = value;
                _draggingIndex = -1;
                MainScroller.Offset = new Vector();
                MenuScroller.Offset = new Vector();
                Refresh();
            }
        }

        public ActionLayoutEditor()
        {
            InitializeComponent();

            _scrollTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(40), DispatcherPriority.Input, (_, _) => ScrollWhileDragging());
            _scrollTimer.Stop();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // Names depend on the language, that could have been changed on another page.
            Refresh();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            StopDragging();
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            if (_draggingIndex < 0)
                return;

            _pointer = e.GetPosition(this);
            Drag();
            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            if (_draggingIndex >= 0)
            {
                e.Pointer.Capture(null);
                StopDragging();
                e.Handled = true;
            }
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            StopDragging();
        }

        private void OnItemPressed(object sender, PointerPressedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.ActionLayoutItem item } &&
                e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                // Items are created again after every move, so the whole editor captures the pointer.
                e.Pointer.Capture(this);
                _pointer = e.GetPosition(this);
                _draggingInMenu = item.IsInMenu;
                _draggingIndex = item.Index;
                _scrollTimer.Start();
                Refresh();
                e.Handled = true;
            }
        }

        private void OnMoveToOtherList(object sender, RoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.ActionLayoutItem item } &&
                _layout.MoveToEnd(item.IsInMenu, item.Index, !item.IsInMenu))
                Refresh();
            e.Handled = true;
        }

        private void OnRemoveSeparator(object sender, RoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.ActionLayoutItem item })
            {
                _layout.RemoveSeparator(item.IsInMenu, item.Index);
                Refresh();
            }
            e.Handled = true;
        }

        private void OnAddSeparatorToMain(object sender, RoutedEventArgs e)
        {
            AddSeparator(false);
            e.Handled = true;
        }

        private void OnAddSeparatorToMenu(object sender, RoutedEventArgs e)
        {
            AddSeparator(true);
            e.Handled = true;
        }

        private void OnReset(object sender, RoutedEventArgs e)
        {
            _layout.Reset();
            Refresh();
            e.Handled = true;
        }

        private void AddSeparator(bool toMenu)
        {
            _layout.AddSeparator(toMenu);
            Refresh();

            // It is added at the end of the list.
            var scroller = toMenu ? MenuScroller : MainScroller;
            Dispatcher.UIThread.Post(scroller.ScrollToEnd, DispatcherPriority.Background);
        }

        private void Drag()
        {
            foreach (var (area, list, isMenu) in new[] { (MainArea, MainList, false), (MenuArea, MenuList, true) })
            {
                if (this.TranslatePoint(_pointer, area) is not { } inArea ||
                    this.TranslatePoint(_pointer, list) is not { } inList ||
                    !new Rect(area.Bounds.Size).Contains(inArea))
                    continue;

                var index = (int)(inList.Y / ITEM_HEIGHT);
                if (_layout.Move(_draggingInMenu, _draggingIndex, isMenu, index))
                {
                    var count = (isMenu ? _layout.Menu : _layout.Main).Count;
                    _draggingInMenu = isMenu;
                    _draggingIndex = Math.Clamp(index, 0, count - 1);
                    Refresh();
                }
                break;
            }
        }

        private void ScrollWhileDragging()
        {
            foreach (var (area, scroller) in new[] { (MainArea, MainScroller), (MenuArea, MenuScroller) })
            {
                if (this.TranslatePoint(_pointer, area) is not { } pos || !new Rect(area.Bounds.Size).Contains(pos))
                    continue;

                var max = Math.Max(0, scroller.Extent.Height - scroller.Viewport.Height);
                var step = pos.Y < ITEM_HEIGHT ? -8 : pos.Y > area.Bounds.Height - ITEM_HEIGHT ? 8 : 0;
                var y = Math.Clamp(scroller.Offset.Y + step, 0, max);
                if (step != 0 && Math.Abs(y - scroller.Offset.Y) > 0.01)
                {
                    scroller.Offset = new Vector(0, y);
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (_draggingIndex >= 0)
                            Drag();
                    }, DispatcherPriority.Background);
                }
                break;
            }
        }

        private void StopDragging()
        {
            _scrollTimer.Stop();
            if (_draggingIndex >= 0)
            {
                _draggingIndex = -1;
                Refresh();
            }
        }

        private void Refresh()
        {
            if (_layout == null)
                return;

            TxtTip.Text = App.Text(_layout.TipKey);
            TxtMain.Text = App.Text(_layout.MainTitleKey);
            TxtMenu.Text = App.Text(_layout.MenuTitleKey);
            BtnAddToMain.IsVisible = _layout.HasSeparators;
            BtnAddToMenu.IsVisible = _layout.HasSeparators;
            MainList.ItemsSource = CreateItems(false);
            MenuList.ItemsSource = CreateItems(true);
        }

        private List<ViewModels.ActionLayoutItem> CreateItems(bool isInMenu)
        {
            var items = new List<ViewModels.ActionLayoutItem>();
            var count = (isInMenu ? _layout.Menu : _layout.Main).Count;
            for (var i = 0; i < count; i++)
                items.Add(new(_layout, isInMenu, i, isInMenu == _draggingInMenu && i == _draggingIndex));
            return items;
        }

        // Same as in styles.
        private const double ITEM_HEIGHT = 26;

        private readonly DispatcherTimer _scrollTimer;
        private ViewModels.ActionLayout _layout = null;
        private Point _pointer = new();
        private bool _draggingInMenu = false;
        private int _draggingIndex = -1;
    }
}
