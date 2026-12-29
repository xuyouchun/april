/* EXPECT
empty 0 True True True
object True Thing True True True
edit 9 1 Size
bad 9 1
hub-ignored Thing True
hub-followed Hub thing
alphabetical False True
bars False False
cleared 4 Hub thing True
*/

import System;
import System.Forms;

using System;
using System.Collections;
using System.Forms;
using System.Forms.Platform;

enum Speed { Fast, Slow }

class Thing
{
    [Property("The name of the thing.", Category = "Identity")]
    public String Name { get; set; } = "Box";
    [Property("How many.", Category = "Identity")]
    public Int32 Size { get; set; } = 3;
    public Boolean Big { get; set; }
    public Speed Mode { get; set; } = Speed.Fast;
}

// PropertyGrid as a control of a program: SelectedObject, ValueChanged, no PropertyHub needed.
class Program
{
    static Int32 RowOf(PropertyGrid grid, String name)
    {
        for (Int32 i = 0; i < grid.RowCount; i++)
        {
            Label? key = grid.RowKey(i) as Label;
            if (key != null && key.Text == name)
                return i;
        }

        return -1;
    }

    static void Enter(TextBox box)
    {
        box.OnKeyDown(new KeyEvent(Key.Enter, Modifiers.None, false));
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("property-grid-control", "null");

        PropertyGrid grid = new PropertyGrid();
        grid.SetBounds(0, 0, 300, 400);
        grid.LayoutChildren();
        Console.WriteLine("empty " + grid.RowCount + " " + (grid.SelectedObject == null) + " " + grid.ToolbarVisible + " " + grid.HelpVisible);

        Thing thing = new Thing();
        grid.SelectedObject = thing;
        grid.LayoutChildren();
        Console.WriteLine("object " + (grid.SelectedObject == thing) + " " + grid.Title + " " + (grid.RowCount > 4) + " " + (RowOf(grid, "Name") >= 0) + " " + (RowOf(grid, "Identity") >= 0));

        List<String> changes = new List<String>();
        grid.ValueChanged += (key) => { changes.Add(key); };
        TextBox size = (TextBox)grid.RowValue(RowOf(grid, "Size"));
        size.Text = "9";
        Enter(size);
        Console.WriteLine("edit " + thing.Size + " " + changes.Count + " " + (changes.Count > 0 ? changes[0] : ""));
        size = (TextBox)grid.RowValue(RowOf(grid, "Size"));
        size.Text = "x";
        Enter(size);
        Console.WriteLine("bad " + thing.Size + " " + changes.Count);

        // the hub is of the IDE: a grid that has an object does not follow it
        Thing other = new Thing();
        other.Name = "Other";
        PropertyHub.ShowObject(other, "Hub thing");
        Console.WriteLine("hub-ignored " + grid.Title + " " + (grid.SelectedObject == thing));
        PropertyGrid follower = new PropertyGrid();
        Console.WriteLine("hub-followed " + follower.Title);

        // an object gives the page of events, the pages, the bars
        grid.SetMode(false, false);
        Console.WriteLine("alphabetical " + grid.Categorized + " " + (RowOf(grid, "Identity") < 0));
        grid.ToolbarVisible = false;
        grid.HelpVisible = false;
        grid.LayoutChildren();
        Console.WriteLine("bars " + grid.ToolbarVisible + " " + grid.HelpVisible);

        grid.SelectedObject = null;
        Console.WriteLine("cleared " + grid.RowCount + " " + grid.Title + " " + (grid.Source != null));
    }
}
