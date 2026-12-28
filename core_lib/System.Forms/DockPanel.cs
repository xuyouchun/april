/*
 *  System.Forms.dll
 *
 *  DockPanel: a tool window of a DockHost (the explorer, the output ...): a title, an icon and a content that fills it. The panel is shown in a group of the layout,
 *  or hidden (the host remembers where it was).
 */

using System;
using System.Drawing;

public class DockPanel : Panel
{
    private int __icon = -1;
    private Control? __content;

    internal DockPanel? __lastNeighbor;
    internal DockSide __lastSide = DockSide.Bottom;
    internal float __lastWeight = 0.25f;
    internal DockSide __autoSide = DockSide.Left;     // the edge strip it is at while it is auto-hidden

    // The name of the panel in the saved layouts: it does not change from a version to the next.
    public string Id;

    // The panel can be hidden by its x.
    public bool Closable = true;

    public DockPanel(string id, string title)
    {
        Id = id;
        Text = title;
        Border = false;
    }

    public DockPanel(string id, string title, Control content) : this(id, title)
    {
        Content = content;
    }

    // The title (the text of the control): the tab and the caption show it.
    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title
    {
        get => Text;
        set
        {
            Text = value;
            if (Parent != null)
                Parent.Invalidate();
        }
    }

    public bool HasIcon => __icon >= 0;

    public IconKind Icon
    {
        get => (IconKind)__icon;
        set
        {
            __icon = (int)value;
            if (Parent != null)
                Parent.Invalidate();
        }
    }

    // The control that the panel is for (it fills the panel).
    public Control? Content
    {
        get => __content;
        set
        {
            if (__content != null)
                Controls.Remove(__content);

            __content = value;
            if (value != null)
            {
                value.Dock = System.Forms.Dock.Fill;
                Controls.Add(value);
            }
        }
    }
}
