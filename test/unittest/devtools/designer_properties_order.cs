/* EXPECT
sorted True
same True True
misc []
[Design] (Name) [Appearance] backColor foreColor text [Layout] anchor dock height width x y [Behavior] contextMenu enabled visible [Events] onClick onGotFocus onLostFocus onResized onTextChanged
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using April.Ide.Core;
using April.Ide.Designer;

// The properties are listed in groups (the Category of [Property]), by name inside a group; the order does not change when a property is written in the file.
class Program
{
    static String Order(List<PropertyItem> items)
    {
        String text = "";
        String group = "";
        for (Int32 i = 0; i < items.Count; i++)
        {
            if (items[i].Group != group)
            {
                group = items[i].Group;
                text += "[" + group + "] ";
            }

            text += items[i].Key + " ";
        }

        return text.Trim();
    }

    static Boolean Sorted(List<PropertyItem> items)
    {
        for (Int32 i = 1; i < items.Count; i++)
            if (items[i].Group == items[i - 1].Group && items[i].Key.ToLower().CompareTo(items[i - 1].Key.ToLower()) < 0)
                return false;

        return true;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-order", "null");

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 500 x 400\n    Button b (width: 80, text: \"Go\", y: 10, x: 10, height: 26)\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.Select(view.File!.Forms[0].Children[0]);
        List<PropertyItem> items = view.Properties.GetItems();
        String before = Order(items);
        Console.WriteLine("sorted " + Sorted(items));

        // a property that the file does not have is written: nothing moves
        PropertyItem? enabled = null;
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == "enabled")
                enabled = items[i];

        view.Properties.Set(enabled!, "false");
        items = view.Properties.GetItems();
        String after = Order(items);
        Console.WriteLine("same " + (before == after) + " " + Sorted(items));

        // the groups are the categories of the attributes: no property is left in Misc
        String misc = "";
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Group == "Misc")
                misc += items[i].Key + " ";

        Console.WriteLine("misc [" + misc.Trim() + "]");
        Console.WriteLine(after);
    }
}
