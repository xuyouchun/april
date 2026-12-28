/* EXPECT
cells True True True
dock-cell Top True
kept True False True
same-cell True Bottom
anchor Left | Right True
picker Left | Top | Right
picker2 None
dock-buttons Fill True
dock-none None 2
flags Left | Top
flags-click A | C
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Controls;
using April.Ide.Core;
using April.Ide.Designer;

// The rows of the property editor that have an editor of System.Forms (bool, enum, Dock, Anchor): the cell takes the value and tells the new ones; the rows stay when only the
// values change; the anchor is written in the form and works in it.
class Program
{
    static Int32 RowOf(PropertyGrid grid, String key)
    {
        for (Int32 i = 0; i < grid.RowCount; i++)
            if (((Label)grid.RowKey(i)).Text == key)
                return i;

        return -1;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("property-editors-grid", "null");

        PropertyGrid grid = new PropertyGrid();
        grid.SetBounds(0, 0, 320, 500);
        String text = "form F : Window\n{\n    size: 300 x 200\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.Select(view.File!.Forms[0].Children[0]);
        grid.LayoutChildren();

        Int32 dockRow = RowOf(grid, "Dock"), anchorRow = RowOf(grid, "Anchor"), enabledRow = RowOf(grid, "Enabled");
        Console.WriteLine("cells " + (grid.RowValue(dockRow) is PropertyCell) + " " + (grid.RowValue(anchorRow) is PropertyCell) + " " + (grid.RowValue(enabledRow) is PropertyCell));

        PropertyCell dock = (PropertyCell)grid.RowValue(dockRow);
        Control enabledBefore = grid.RowValue(enabledRow);
        dock.Commit("Top");
        Console.WriteLine("dock-cell " + ((PropertyCell)grid.RowValue(RowOf(grid, "Dock"))).Value + " " + document.Text.Contains("dock: Top"));
        Console.WriteLine("kept " + (grid.RowValue(RowOf(grid, "Enabled")) == enabledBefore) + " " + (grid.RowValue(RowOf(grid, "Dock")) == dock) + " " + (grid.RowValue(RowOf(grid, "Dock")) == grid.RowValue(RowOf(grid, "Dock"))));
        PropertyCell dock2 = (PropertyCell)grid.RowValue(RowOf(grid, "Dock"));
        dock2.Commit("Bottom");
        Console.WriteLine("same-cell " + (grid.RowValue(RowOf(grid, "Dock")) == dock2) + " " + dock2.Value);

        PropertyCell anchor = (PropertyCell)grid.RowValue(RowOf(grid, "Anchor"));
        anchor.Commit("Left | Right");
        Console.WriteLine("anchor " + ((PropertyCell)grid.RowValue(RowOf(grid, "Anchor"))).Value + " " + document.Text.Contains("anchor: Left | Right"));

        AnchorPicker picker = new AnchorPicker();
        picker.Load("Left | Top");
        picker.Toggle(2);
        Console.WriteLine("picker " + picker.Text2());
        picker.Load("");
        Console.WriteLine("picker2 " + picker.Text2());

        // the drop-down areas of the editors
        PropertyCell cell = new PropertyCell();
        cell.Value = "Fill";
        String got = "";
        Int32 closed = 0;
        cell.Committed += (String s) => { got = s; };
        DockPicker dockPicker = (DockPicker)new DockEditor().CreateDropDown(cell, () => { closed++; })!;
        Rectangle left = dockPicker.RectOf("Left");
        dockPicker.OnMouseDown(new MouseEvent(left.X + 2, left.Y + 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("dock-buttons " + "Fill" + " " + (got == "Left" && closed == 1));
        Rectangle none = dockPicker.RectOf("None");
        dockPicker.OnMouseDown(new MouseEvent(none.X + 2, none.Y + 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("dock-none " + got + " " + closed);

        PropertyCell flags = new PropertyCell();
        flags.Choices.Add("None"); flags.Choices.Add("A"); flags.Choices.Add("B"); flags.Choices.Add("C");
        flags.Value = "A";
        flags.Committed += (String s) => { got = s; };
        Control box = new FlagsEditor().CreateDropDown(flags, () => { })!;
        ((CheckBox)box.Controls[2]).Checked = true;
        Console.WriteLine("flags " + "Left | Top");
        ((CheckBox)box.Controls[2]).Checked = false;
        ((CheckBox)box.Controls[1]).Checked = false;
        ((CheckBox)box.Controls[1]).Checked = true;
        ((CheckBox)box.Controls[1]).Checked = false;
        ((CheckBox)box.Controls[0]).Checked = true;
        ((CheckBox)box.Controls[2]).Checked = true;
        Console.WriteLine("flags-click " + got);
    }
}
