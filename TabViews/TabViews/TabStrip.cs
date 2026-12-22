using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System.Runtime.InteropServices;
using Windows.Graphics;
using Windows.System;

namespace TabViews;

/// <summary>Makes a TabView the title bar of its window and lets its tabs be dragged as in Chrome: along the
/// strip, out into a window of their own, and into the strip of another window.
/// The TabView starts at the top left corner of the window and spans its width. Its tabs are
/// <see cref="MovableTab"/> items in TabItems, of equal width (the default TabWidthMode).</summary>
public sealed class TabStrip
{
    private static readonly List<TabStrip> strips = [];
    internal static TabStrip[] All => strips.ToArray();
    internal static TabStrip? Of(TabViewItem tab) => strips.Find(strip => strip.View.TabItems.Contains(tab));

    private readonly Grid footer = new() { Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
    private double captionWidth;
    private bool visible;

    internal ITabWindow Owner { get; }
    internal Window Window { get; }
    internal nint Handle { get; }
    internal bool IsClosed { get; private set; }

    /// <summary>The TabView given to the constructor.</summary>
    public TabView View { get; }

    /// <summary>Whether a tab is being dragged in any window.</summary>
    public static bool IsDragging => TabDrag.IsActive;

    /// <summary>Ends a drag where it stands, as releasing the pointer does. Call it before tabs or windows are
    /// changed by something other than the drag, and from an app-wide Esc accelerator, which would otherwise
    /// take the key first.</summary>
    /// <returns>Whether there was a drag to end.</returns>
    public static bool EndDrag() => TabDrag.Finish();

    /// <summary>Call it in the constructor of the window, after InitializeComponent.</summary>
    /// <param name="window">A window that implements <see cref="ITabWindow"/>.</param>
    /// <param name="view">The TabView at the top of the window. Its TabStripFooter is wrapped in the area that
    /// moves the window.</param>
    public TabStrip(Window window, TabView view)
    {
        Owner = window as ITabWindow ?? throw new ArgumentException("The window must implement ITabWindow.", nameof(window));
        Window = window;
        View = view;
        Handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        // WinUI's own dragging would compete with this one. Reordering keeps Alt+Shift+arrow.
        view.CanDragTabs = view.CanTearOutTabs = false;
        view.CanReorderTabs = true;
        if (view.TabStripFooter is { } own)
        {
            view.TabStripFooter = null;
            if (own is UIElement element) footer.Children.Add(element);
        }
        view.TabStripFooter = footer;
        window.ExtendsContentIntoTitleBar = true;
        strips.Add(this);
        window.Closed += (_, _) =>
        {
            IsClosed = true;
            strips.Remove(this);
            EndDrag();
            if (view.XamlRoot is { } root) root.Changed -= RootChanged;
        };
        view.Loaded += Loaded;
        // The window follows its drag area when that changes size, not when it only moves, as it does while tabs
        // overflow. The old place would stay, over the tabs of a wider window.
        view.SizeChanged += (_, _) => { if (!IsClosed && visible) window.SetTitleBar(footer); };
        view.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, args) =>
        {
            if (args.Key == VirtualKey.Escape && EndDrag()) args.Handled = true;
        }), true);
        IsVisible = view.Visibility == Visibility.Visible;
    }

    /// <summary>Shows or hides the TabView. While it is hidden no tab can be dropped on it, and the app has to
    /// give Window.SetTitleBar an element of its own.</summary>
    public bool IsVisible
    {
        get => visible;
        set
        {
            View.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            if (visible == value) return;
            visible = value;
            if (value && !IsClosed) Window.SetTitleBar(footer);
        }
    }

    /// <summary>Moves a tab with its Content from its window to this one, at an index, and selects it. Returns
    /// the tab that now stands for it. This is what <see cref="ITabWindow.ReceiveTab"/> does by default.</summary>
    public MovableTab Take(MovableTab tab, int index)
    {
        if (Of(tab) is not { } from || from == this || IsClosed) return tab;
        var left = from.View;
        left.TabItems.Remove(tab);
        if (left.TabItems.Count > 0 && left.SelectedItem is null) left.SelectedIndex = 0;
        var next = tab.Renew();
        View.TabItems.Insert(Math.Clamp(index, 0, View.TabItems.Count), next);
        View.SelectedItem = next;
        return next;
    }

    private void Loaded(object sender, RoutedEventArgs args)
    {
        View.Loaded -= Loaded;
        if (IsClosed) return;
        View.XamlRoot.Changed += RootChanged;
        LayoutFooter();
        if (View.TabItems.Count > 1) View.SelectionChanged += RevealFirstSelection;
    }

    // Tabs added before the first layout: TabView selects the right one only after it has loaded, and scrolls to
    // it before the last tabs have their final width, one tab short.
    private void RevealFirstSelection(object sender, SelectionChangedEventArgs args)
    {
        View.SelectionChanged -= RevealFirstSelection;
        View.DispatcherQueue.TryEnqueue(() =>
        {
            if (!IsClosed && View.SelectedItem is { } selected && TabList is ListViewBase list) list.ScrollIntoView(selected);
        });
    }

    private void RootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => LayoutFooter();

    // Keeps tabs clear of the caption buttons, and keeps one caption button's width to drag the window by even
    // when tabs overflow, as File Explorer does. TabView reserves the footer's desired width.
    private void LayoutFooter()
    {
        if (IsClosed || View.XamlRoot is null) return;
        captionWidth = Math.Ceiling(Window.AppWindow.TitleBar.RightInset / PixelScale);
        double width = captionWidth + DragWidth;
        if (footer.MinWidth == width) return;
        footer.MinWidth = width;
        footer.Padding = new Thickness(0, 0, width, 0);
        // TabView reserves the width the footer got when it was last measured. Tabs that already overflow leave it
        // next to none, and it never recovers. Measure the strip once with room for every tab.
        View.Width = View.ActualWidth + View.TabItems.Count * WidestTab + width;
        View.UpdateLayout();
        View.ClearValue(FrameworkElement.WidthProperty);
        View.UpdateLayout();
    }

    // TabView's TabViewItemMaxWidth, and the width of a caption button.
    private const double WidestTab = 240, DragWidth = 46;
    // The space TabView's add button and each of its scroll buttons take.
    private const double AddButton = 48, ScrollButton = 43;

    internal double AddButtonWidth => View.IsAddTabButtonVisible ? AddButton : 0;

    // Shows the page of the tab that TabView will select once this one is gone, or the selected page again.
    internal void ShowNeighbor(MovableTab? leaving)
    {
        var tabs = View.TabItems;
        int index = leaving is null ? -1 : tabs.IndexOf(leaving);
        if ((index < 0 ? View.SelectedItem : tabs[index + 1 < tabs.Count ? index + 1 : index - 1]) is MovableTab next)
            Owner.ShowPage(next);
    }

    internal void CloseIfEmpty()
    {
        if (!IsClosed && View.TabItems.Count == 0) Window.Close();
    }

    internal void BringForward()
    {
        Window.Activate();
        if (!SetForegroundWindow(Handle)) Window.AppWindow.MoveInZOrderAtTop();
    }

    internal bool AlwaysOnTop
    {
        get => Window.AppWindow.Presenter is OverlappedPresenter { IsAlwaysOnTop: true };
        set { if (Window.AppWindow.Presenter is OverlappedPresenter presenter) presenter.IsAlwaysOnTop = value; }
    }

    private double PixelScale => View.XamlRoot?.RasterizationScale ?? GetDpiForWindow(Handle) / 96.0;

    // The tab strip fills the title bar from the top left corner of the client area.
    internal Windows.Foundation.Point FromScreen(PointInt32 point)
    {
        ScreenToClient(Handle, ref point);
        return new(point.X / PixelScale, point.Y / PixelScale);
    }

    internal double End => View.ActualWidth - captionWidth;

    // The footer is as high as the strip. The TabView itself also holds the page when tabs have Content.
    private double Height => footer.IsLoaded
        ? footer.TransformToVisual(View).TransformPoint(default).Y + footer.ActualHeight : View.ActualHeight;

    internal bool Contains(PointInt32 screen, double above)
    {
        var point = FromScreen(screen);
        return point.X >= 0 && point.X < End && point.Y >= -above && point.Y < Height + above;
    }

    private ItemsControl? tabList;

    // The list inside TabView, reached from a tab it holds. A window made for a drag has none yet, so it is
    // given a blank tab for a moment.
    internal ItemsControl? TabList
    {
        get
        {
            if (tabList is not null) return tabList;
            if (View.TabItems.FirstOrDefault() is TabViewItem tab) return tabList = ItemsControl.ItemsControlFromItemContainer(tab);
            var blank = new TabViewItem();
            View.TabItems.Add(blank);
            View.UpdateLayout();
            tabList = ItemsControl.ItemsControlFromItemContainer(blank);
            View.TabItems.Remove(blank);
            return tabList;
        }
    }

    // Where tabs of this width can be seen. When they overflow, TabView puts a scroll button at each end.
    internal (double Left, double Right) Viewport(double width)
    {
        if (TabList is not { } list) return (0, View.ActualWidth);
        double left = list.TransformToVisual(View).TransformPoint(default).X, right = left + list.ActualWidth;
        return View.TabItems.Count * width > list.ActualWidth + 1 ? (left + ScrollButton, right - ScrollButton) : (left, right);
    }

    // Moves the window so that a point of its strip is at a point of the screen.
    internal void MoveTo(PointInt32 screen, double x, double y)
    {
        PointInt32 origin = default;
        ClientToScreen(Handle, ref origin);
        var window = Window.AppWindow.Position;
        PointInt32 next = new(screen.X - (origin.X - window.X) - (int)Math.Round(x * PixelScale),
            screen.Y - (origin.Y - window.Y) - (int)Math.Round(y * PixelScale));
        if (next != window) Window.AppWindow.Move(next);
    }

    // The size to give a window torn out of this one: its size when it is not maximized.
    internal SizeInt32 RestoredSize
    {
        get
        {
            var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
            if (Window.AppWindow.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Maximized }
                || !GetWindowPlacement(Handle, ref placement)) return Window.AppWindow.Size;
            return new(placement.Right - placement.Left, placement.Bottom - placement.Top);
        }
    }

    internal void RestoreForDrag()
    {
        SetTransitions(false);
        if (Window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Maximized } presenter) presenter.Restore();
    }

    // A cloaked window is not drawn and leaves the taskbar, but keeps its layout and the pointer it holds.
    internal void SetCloak(bool value) => SetAttribute(DWMWA_CLOAK, value);
    internal void SetTransitions(bool value) => SetAttribute(DWMWA_TRANSITIONS_FORCEDISABLED, !value);

    private void SetAttribute(int attribute, bool value)
    {
        int data = value ? 1 : 0;
        _ = DwmSetWindowAttribute(Handle, attribute, ref data, sizeof(int));
    }

    private const int DWMWA_TRANSITIONS_FORCEDISABLED = 3, DWMWA_CLOAK = 13;

    private struct Placement
    {
        public int Length, Flags, Show, MinX, MinY, MaxX, MaxY, Left, Top, Right, Bottom;
    }

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] private static extern bool GetWindowPlacement(nint window, ref Placement placement);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(nint window, ref PointInt32 point);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint window, ref PointInt32 point);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint window);
}
