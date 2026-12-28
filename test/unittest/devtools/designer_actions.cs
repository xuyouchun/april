/* EXPECT
menu Cut|Copy|Paste|Delete|Rename|View Code|-|Bring to Front|Send to Back|-|Remove Image Resource
enabled form False | label True
nudge x: 11, y: 10,
nudge-grid x: 19
front a-b-c -> b c a
back a b c
delete 2
key-delete 1
button ... True
invoked image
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

class Probe : PropertySource
{
    public String Invoked = "";
    public override List<PropertyItem> GetItems()
    {
        List<PropertyItem> items = new List<PropertyItem>();
        PropertyItem item = new PropertyItem("image", "", "");
        item.Button = "...";
        items.Add(item);
        return items;
    }

    public override Boolean Set(PropertyItem item, String value) => true;
    public override void Invoke(PropertyItem item) { Invoked = item.Key; }
}

// What the buttons of the bar did is in the menu of the right button and the keys; the property editor has a button for a dialog.
class Program
{
    static DesignGlass FindGlass(Control c)
    {
        for (Int32 i = 0; i < c.Controls.Count; i++)
        {
            if (c.Controls[i] is DesignGlass)
                return (DesignGlass)c.Controls[i];

            DesignGlass? g = FindGlassIn(c.Controls[i]);
            if (g != null)
                return g;
        }

        return null!;
    }

    static DesignGlass? FindGlassIn(Control c)
    {
        for (Int32 i = 0; i < c.Controls.Count; i++)
        {
            if (c.Controls[i] is DesignGlass)
                return (DesignGlass)c.Controls[i];

            DesignGlass? g = FindGlassIn(c.Controls[i]);
            if (g != null)
                return g;
        }

        return null;
    }

    static String Order(FormNode form)
    {
        String s = "";
        for (Int32 i = 0; i < form.Children.Count; i++)
            s += (i > 0 ? " " : "") + form.Children[i].Name;
        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-actions", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n    Label b (text: \"B\", x: 10, y: 40, width: 80, height: 20)\n    Label c (text: \"C\", x: 10, y: 70, width: 80, height: 20)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.SnapGrid = 8;
        DesignGlass glass = FindGlass(view);

        String items = "";
        MenuItem root = glass.ContextMenu!.Items;
        for (Int32 i = 0; i < root.Count; i++)
            items += (i > 0 ? "|" : "") + (root[i].IsSeparator ? "-" : root[i].Text);
        Console.WriteLine("menu " + items);

        view.Select(view.File!.Forms[0]);
        view.UpdateMenu();
        Boolean formDelete = root[0].Enabled;
        view.Select(view.File!.Forms[0].Children[0]);
        view.UpdateMenu();
        Console.WriteLine("enabled form " + formDelete + " | label " + root[0].Enabled);

        glass.OnKeyDown(new KeyEvent(Key.Right, Modifiers.None, false));
        String t = document.Text;
        Console.WriteLine("nudge " + t.Substring(t.IndexOf("x: 11"), 13));
        glass.OnKeyDown(new KeyEvent(Key.Right, Modifiers.Shift, false));
        t = document.Text;
        Console.WriteLine("nudge-grid " + t.Substring(t.IndexOf("x: 19"), 5));
        document.Buffer.Undo();
        document.Buffer.Undo();

        view.Select(view.File!.Forms[0].Children[0]);
        view.BringToFront();
        Console.WriteLine("front a-b-c -> " + Order(view.File!.Forms[0]));
        view.Select(view.File!.Forms[0].Children[2]);
        view.SendToBack();
        Console.WriteLine("back " + Order(view.File!.Forms[0]));

        view.Select(view.File!.Forms[0].Children[0]);
        view.DeleteSelected();
        Console.WriteLine("delete " + view.File!.Forms[0].Children.Count);
        view.Select(view.File!.Forms[0].Children[0]);
        glass.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        Console.WriteLine("key-delete " + view.File!.Forms[0].Children.Count);

        // the button of the property editor
        Probe probe = new Probe();
        PropertyHub.Show(probe);
        PropertyGrid grid = new PropertyGrid();
        grid.SetBounds(0, 0, 300, 200);
        grid.LayoutChildren();
        Control field = grid.RowValue(0);
        Button? more = field.Tag as Button;
        Console.WriteLine("button " + (more == null ? "none" : more.Text) + " " + (field.Controls.Count == 2));
        more!.OnClick();
        Console.WriteLine("invoked " + probe.Invoked);
    }
}
