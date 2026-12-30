/* EXPECT
single 1 2
multi 3 0
ctrl 3 True
shift 3 True
keys 3 3
all 6
off 1 True
*/

import System;
import System.Forms;

using System;
using System.Forms;
using System.Forms.Platform;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Application.Initialize("t", "null");
        Window w = new Window("t", 300, 300);
        ListView list = new ListView();
        w.Controls.Add(list);
        list.SetBounds(0, 0, 280, 280);
        list.AddColumn("n", 100);
        for (Int32 i = 0; i < 6; i++)
            list.AddItem("item" + i);
        list.Changed();

        // without MultiSelect one item is selected
        list.ItemClick(1, Modifiers.Control, false);
        list.ItemClick(2, Modifiers.Control, false);
        Console.WriteLine("single " + list.SelectedCount + " " + list.SelectedIndex);

        list.MultiSelect = true;
        list.SelectedIndex = 0;
        list.ItemClick(2, Modifiers.Control, false);
        list.ItemClick(4, Modifiers.Control, false);
        Console.WriteLine("multi " + list.SelectedCount + " " + list.SelectedIndices[0] + (list.SelectedIndex == 4 ? "" : "?"));
        list.ItemClick(2, Modifiers.Control, false);
        list.ItemClick(2, Modifiers.Control, false);
        Console.WriteLine("ctrl " + list.SelectedCount + " " + (list.IsSelected(0) && list.IsSelected(2) && list.IsSelected(4)));
        list.ItemClick(1, Modifiers.None, false);
        list.ItemClick(3, Modifiers.Shift, false);
        Console.WriteLine("shift " + list.SelectedCount + " " + (list.IsSelected(1) && list.IsSelected(2) && list.IsSelected(3)));

        // Shift and the arrow extend the range, Ctrl+A takes all
        list.SelectedIndex = 1;
        list.HandleKey(Key.Down, 1, Modifiers.Shift);
        list.HandleKey(Key.Down, 1, Modifiers.Shift);
        Console.WriteLine("keys " + list.SelectedCount + " " + list.SelectedIndex);
        list.HandleKey(Key.A, 1, Modifiers.Control);
        Console.WriteLine("all " + list.SelectedCount);

        list.MultiSelect = false;
        Console.WriteLine("off " + list.SelectedCount + " " + (list.SelectedIndex >= 0));
    }
}
