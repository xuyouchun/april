/*
 *  April.Ide.Core.dll
 *
 *  ToolWindows: the windows that a library adds to the IDE (the toolbox of the form designer). A library registers a kind (an id, a title, an icon, how to make the control, and
 *  where it is at the start); the shell makes a dock panel for each one, lists it in the View menu (command "view.<id>") and puts it in the layout, also in a layout that was
 *  saved before the kind was known.
 *
 *  The Properties window is not a kind of this list: it belongs to the IDE (it shows any object).
 */

using System;
using System.Collections;
using System.Forms;

public class ToolWindowKind
{
    public string Id = "";
    public string Title = "";
    public IconKind Icon = IconKind.Settings;
    public DockSide Side = DockSide.Right;          // the edge where it is at the start
    public float Size = 0.2f;                       // and its share of the width (or of the height) of the window
    public Func<Control> Create = () => new Panel();

    public ToolWindowKind(string id, string title)
    {
        Id = id;
        Title = title;
    }
}

public static class ToolWindows
{
    private static List<ToolWindowKind> __kinds = new List<ToolWindowKind>();

    public static List<ToolWindowKind> Kinds => __kinds;

    // Adds a kind (one with the id that is known is taken out first, so a library can register again).
    public static void Add(ToolWindowKind kind)
    {
        for (int i = 0; i < __kinds.Count; i++)
        {
            if (__kinds[i].Id == kind.Id)
            {
                __kinds.RemoveAt(i);
                break;
            }
        }

        __kinds.Add(kind);
    }

    public static ToolWindowKind? Find(string id)
    {
        for (int i = 0; i < __kinds.Count; i++)
            if (__kinds[i].Id == id)
                return __kinds[i];

        return null;
    }
}
