namespace TabViews;

/// <summary>What a window tells <see cref="TabStrip"/> so that its tabs can be dragged to other windows.
/// Implement it on a class derived from <see cref="Microsoft.UI.Xaml.Window"/>. All windows share one UI thread.</summary>
public interface ITabWindow
{
    /// <summary>The strip made for this window.</summary>
    TabStrip Strip { get; }

    /// <summary>Makes a window without tabs for a tab that is dragged out. Do not show or activate it.</summary>
    ITabWindow CreateWindow();

    /// <summary>Moves a tab, and whatever it stands for, from its window to this one, and returns the tab that
    /// now stands for it: a <see cref="MovableTab"/> cannot be used in a second window, see
    /// <see cref="MovableTab.Renew"/>. The new tab must be at the given index and selected.
    /// The default moves the tab with its Content.</summary>
    MovableTab ReceiveTab(MovableTab tab, int index) => Strip.Take(tab, index);

    /// <summary>Shows the page of a tab that is about to be selected, before the dragged tab leaves. Only needed
    /// when pages are kept outside TabViewItem.Content.</summary>
    void ShowPage(MovableTab tab) { }

    /// <summary>A drag has ended. Called for every window, also after a drag inside one strip. A place to load
    /// what was put off while the tab was carried around. Windows emptied by the drag close after this.</summary>
    void DragEnded() { }
}
