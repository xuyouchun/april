/* EXPECT
strip 2 Two False
menu 2 1
grid 2
tree 1
status 2 B
light False
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.ToolItems;

// FormBuilder.Place (what the code of a form file calls) gives the parts to the control that shows them: the items to their tool strip, the columns to their grid, and so on.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        ToolStrip strip = new ToolStrip();
        ToolItem a = new ToolButton();
        ToolSplitButton b = new ToolSplitButton();
        a.Text = "One";
        b.Text = "Two";
        MenuItem m1 = new MenuItem(), m2 = new MenuItem();
        FormBuilder.Place(b, m1);
        FormBuilder.Place(b, m2);
        FormBuilder.Place(strip, a);
        FormBuilder.Place(strip, b);
        Console.WriteLine("strip " + strip.Count + " " + strip[1].Text + " " + (strip[0] is ToolSplitButton));
        Console.WriteLine("menu " + b.DropDown!.Items.Count + " " + 1);

        DataGrid grid = new DataGrid();
        FormBuilder.Place(grid, new DataGridColumn());
        FormBuilder.Place(grid, new DataGridColumn());
        Console.WriteLine("grid " + grid.Columns.Count);

        TreeView tree = new TreeView();
        FormBuilder.Place(tree, new TreeNode());
        Console.WriteLine("tree " + tree.Nodes.Count);

        StatusBar bar = new StatusBar();
        StatusSection s1 = new StatusSection(), s2 = new StatusSection();
        s1.Text = "A";
        s2.Text = "B";
        FormBuilder.Place(bar, s1);
        FormBuilder.Place(bar, s2);
        Console.WriteLine("status " + bar.SectionCount + " " + s2.Text);

        // a program has the light theme unless it asks for another one
        Console.WriteLine("light " + Application.FollowSystemTheme);
    }
}
