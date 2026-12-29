/* EXPECT
loaded 0 3 x-x 2
box xxx 1 1
row xxx 0 1
space -xx 2
insert --xx
remove -xx
clear 0 0
toolbox True True
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;
import April.DevTools.Controls;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.Ide.Core;
using April.Ide.Designer;
using April.DevTools.Controls;

// CheckedListBox: made by the loader (`items`, `checked`), a click on the box and Space check the rows, the indexes follow Insert and RemoveAt.
class Program
{
    static String Checks(CheckedListBox list)
    {
        String text = "";
        for (Int32 i = 0; i < list.Count; i++)
            text += list.GetItemChecked(i) ? "x" : "-";

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-checked", "null");

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 400 x 300\n    CheckedListBox list (x: 10, y: 10, width: 140, height: 100, items: [\"A\" \"B\" \"C\"], checked: [0 2], onItemCheck: Changed)\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        CheckedListBox list = (CheckedListBox)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0])!;
        ToolboxCatalog.RegisterDefaults();
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + list.Count + " " + Checks(list) + " " + list.CheckedCount);

        // the box, the row, the key
        Int32 fired = 0;
        list.ItemCheck += (i) => { fired++; };
        list.SetBounds(0, 0, 140, 100);
        Int32 rowH = list.RowHeight;
        list.OnMouseDown(new MouseEvent(8, rowH + 3, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("box " + Checks(list) + " " + list.SelectedIndex + " " + fired);
        list.OnMouseDown(new MouseEvent(100, 3, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("row " + Checks(list) + " " + list.SelectedIndex + " " + fired);
        list.OnKeyDown(new KeyEvent(Key.Space, Modifiers.None, false));
        Console.WriteLine("space " + Checks(list) + " " + fired);

        // the indexes
        list.Insert(1, "X");
        Console.WriteLine("insert " + Checks(list));
        list.RemoveAt(0);
        Console.WriteLine("remove " + Checks(list));
        list.Clear();
        Console.WriteLine("clear " + list.Count + " " + list.CheckedCount);

        // the toolbox and the events
        Boolean found = false;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (ToolboxCatalog.Entries[i].TypeName == "CheckedListBox")
                found = ToolboxCatalog.Entries[i].Category == ToolboxCatalog.CommonControls && !ToolboxCatalog.Entries[i].IsComponent;

        Console.WriteLine("toolbox " + found + " " + (FormEvents.For("CheckedListBox", false).IndexOf("ItemCheck") >= 0));
    }
}
