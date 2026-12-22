using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace TabViews.Sample;

// Everything a window needs: a strip, a way to make another window, and MovableTab items.
public sealed partial class MainWindow : Window, ITabWindow
{
    private static int made;

    public TabStrip Strip { get; }

    public MainWindow()
    {
        InitializeComponent();
        Strip = new TabStrip(this, Tabs);
    }

    public ITabWindow CreateWindow() => new MainWindow();

    internal void AddTab()
    {
        string name = $"{++made} page";
        var tab = new MovableTab
        {
            Header = name,
            IconSource = new SymbolIconSource { Symbol = Symbol.Document },
            Content = new TextBox { Text = $"{name}: type here, then drag the tab to another window.", AcceptsReturn = true, Margin = new Thickness(16) }
        };
        ToolTipService.SetToolTip(tab, name);
        Tabs.TabItems.Add(tab);
        Tabs.SelectedItem = tab;
    }

    private void AddClicked(TabView sender, object args) => AddTab();

    private void CloseRequested(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        TabStrip.EndDrag();
        sender.TabItems.Remove(args.Tab);
        if (sender.TabItems.Count == 0) Close();
    }
}
