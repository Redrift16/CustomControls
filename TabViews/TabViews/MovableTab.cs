using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace TabViews;

/// <summary>A tab that can be dragged by <see cref="TabStrip"/>.</summary>
// TabViewItem changes to a faded drag look by itself once a pressed pointer moves, so its move handling is left
// out: here a dragged tab keeps its look. Themes/Generic.xaml names this type so that XAML knows its base type.
public sealed partial class MovableTab : TabViewItem
{
    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerRoutedEventArgs args)
    {
        base.OnPointerPressed(args);
        TabDrag.Press(this, args);
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerRoutedEventArgs args) => TabDrag.Move(this, args);

    /// <summary>Makes a tab for another window and hands over the header, icon, content, tag, tooltip, menu and
    /// accessible name. This tab must have been removed from its TabView. Event handlers and bindings stay behind.</summary>
    // A TabViewItem keeps sending its arrow keys and close requests to the first TabView it was in, and the app
    // fails once that window has closed. No public API changes this, so another window gets a tab of its own.
    public MovableTab Renew()
    {
        var (header, content, icon, menu, tip) = (Header, Content, IconSource, ContextFlyout, ToolTipService.GetToolTip(this));
        var next = new MovableTab
        {
            HeaderTemplate = HeaderTemplate, ContentTemplate = ContentTemplate, IsClosable = IsClosable, Tag = Tag
        };
        AutomationProperties.SetName(next, AutomationProperties.GetName(this));
        // An element has one parent at a time.
        Header = Content = Tag = null;
        IconSource = null;
        ContextFlyout = null;
        ToolTipService.SetToolTip(this, null);
        next.Header = header;
        next.Content = content;
        next.IconSource = icon;
        next.ContextFlyout = menu;
        if (tip is not null) ToolTipService.SetToolTip(next, tip);
        return next;
    }
}
