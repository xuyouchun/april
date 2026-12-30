/* EXPECT
items 3 a 42 True
text a|42|
fixed True
chosen 42 42
*/

import System;
import System.Forms;

using System;
using System.Forms;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Application.Initialize("t", "null");
        Window w = new Window("t", 300, 300);
        ComboBox combo = new ComboBox();
        w.Controls.Add(combo);
        combo.SetBounds(0, 0, 120, 100);

        // the items are objects; the list shows their text
        combo.Add("a");
        combo.Add((Object)42);
        combo.Add("x" + combo.Count);
        Console.WriteLine("items " + combo.Count + " " + combo[0] + " " + combo[1] + " " + (combo[1] is Int32));
        Console.WriteLine("text " + combo.TextAt(0) + "|" + combo.TextAt(1) + "|");

        // the height is the one of the text
        Console.WriteLine("fixed " + (combo.Height == combo.FixedHeight && combo.Height < 100));

        combo.SelectedIndex = 1;
        Console.WriteLine("chosen " + combo.SelectedItem + " " + combo.SelectedText);
    }
}
