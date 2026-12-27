/* EXPECT
bar True
off-bar Arrow
dragging SizeWE
choices None Top Fill None
written Fill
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

// The pointer over the bar of a split container shows the way that the bar moves, also while it is dragged; the lists of the enums have the names of the enum values.
class Program
{
    static DesignGlass? FindGlass(Control c)
    {
        if (c is DesignGlass)
            return (DesignGlass)c;

        for (Int32 i = 0; i < c.Controls.Count; i++)
        {
            DesignGlass? g = FindGlass(c.Controls[i]);
            if (g != null)
                return g;
        }

        return null;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-splitter", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    SplitContainer s (x: 10, y: 10, width: 200, height: 100)\n    Label a (text: \"A\", x: 10, y: 150, width: 80, height: 20, dock: Fill)\n    Label b (text: \"B\", x: 10, y: 200, width: 80, height: 20)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        Int32 ox = view.ClientOrigin.X, oy = view.ClientOrigin.Y;
        DesignGlass glass = FindGlass(view)!;

        Int32 barX = -1;
        for (Int32 x = 12; x < 208; x++)
        {
            glass.OnMouseMove(new MouseEvent(ox + x, oy + 60, MouseButton.Left, 0, Modifiers.None));
            if (glass.Cursor == CursorKind.SizeWE && barX < 0)
                barX = x;
        }

        Console.WriteLine("bar " + (barX > 0));
        glass.OnMouseMove(new MouseEvent(ox + 400, oy + 250, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("off-bar " + glass.Cursor);
        glass.OnMouseDown(new MouseEvent(ox + barX + 1, oy + 60, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + barX + 21, oy + 60, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("dragging " + glass.Cursor);
        glass.OnMouseUp(new MouseEvent(ox + barX + 21, oy + 60, MouseButton.Left, 1, Modifiers.None));

        FormNode form = view.File!.Forms[0];
        view.Select(form.Children[2]);
        List<PropertyItem> items = view.Properties.GetItems();
        PropertyItem? dock = null;
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == "dock")
                dock = items[i];

        Console.WriteLine("choices " + dock!.Choices[0] + " " + dock.Choices[1] + " " + dock.Choices[5] + " " + dock.Value);
        view.Select(view.File!.Forms[0].Children[1]);
        items = view.Properties.GetItems();
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == "dock")
                Console.WriteLine("written " + items[i].Value);
    }
}
