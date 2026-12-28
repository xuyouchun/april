/* EXPECT
groups Design Appearance Layout Behavior Events
group-of Layout Appearance Behavior Events
grouped text width x tag onClick
can-reorder True False
drop 0 1 2 3
move-last True a-b-c -> b-c-a
undo a-b-c
move-first True c-a-b
same False
move-middle a-c-b
selected c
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

// The order of the controls of a container (dragged with the mouse), and the groups of the properties.
class Program
{
    static String Order(FormNode n)
    {
        String s = "";
        for (Int32 i = 0; i < n.Children.Count; i++)
            s += (i > 0 ? "-" : "") + n.Children[i].Name;
        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-order", "null");

        Console.WriteLine("groups " + String.Join(" ", FormDesignerView.Groups));
        Console.WriteLine("group-of " + FormDesignerView.GroupOf("width") + " " + FormDesignerView.GroupOf("Text") + " " + FormDesignerView.GroupOf("tag") + " " + FormDesignerView.GroupOf("onClick"));

        String text = "form F : Window\n{\n    size: 300 x 300\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n    Label b (text: \"B\", x: 10, y: 40, width: 80, height: 20)\n    Label c (text: \"C\", x: 10, y: 70, width: 80, height: 20)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        TextBox code = new TextBox(document.Buffer);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        Int32 ox = view.ClientOrigin.X, oy = view.ClientOrigin.Y;

        FormNode form = view.File!.Forms[0];
        FormNode first = form.Children[0];
        document.Buffer.Replace(document.Text.IndexOf("}\n"), 0, "    Button d (onClick: go, tag: 1, width: 5, x: 2, text: \"D\")\n");
        String keys = "";
        List<FormProperty> grouped = FormDesignerView.Grouped(view.File!.Forms[0].Children[3].Properties);
        for (Int32 i = 0; i < grouped.Count; i++)
            keys += (i > 0 ? " " : "") + grouped[i].Key;
        Console.WriteLine("grouped " + keys);
        document.Buffer.Undo();
        first = view.File!.Forms[0].Children[0];
        Console.WriteLine("can-reorder " + view.CanReorder(first) + " " + view.CanReorder(form));

        // the form is at ClientOrigin in the glass; the labels are at y 10, 40, 70 (20 high) in it
        Console.WriteLine("drop " + view.DropIndex(first, ox + 18, oy + 25) + " " + view.DropIndex(first, ox + 18, oy + 52) + " " + view.DropIndex(first, ox + 18, oy + 90) + " " + (view.DropIndex(first, ox + 18, oy + 200) + 1));

        bool r1 = view.MoveNode(first, 2);
        Console.WriteLine("move-last " + r1 + " " + "a-b-c -> " + Order(view.File!.Forms[0]));
        document.Buffer.Undo();
        Console.WriteLine("undo " + Order(view.File!.Forms[0]));
        bool r2 = view.MoveNode(view.File!.Forms[0].Children[2], 0);
        Console.WriteLine("move-first " + r2 + " " + Order(view.File!.Forms[0]));
        bool r3 = view.MoveNode(view.File!.Forms[0].Children[0], 0);
        Console.WriteLine("same " + r3);
        view.MoveNode(view.File!.Forms[0].Children[0], 1);
        Console.WriteLine("move-middle " + Order(view.File!.Forms[0]));
        Console.WriteLine("selected " + view.Selected!.Name);
    }
}
