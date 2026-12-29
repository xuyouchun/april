/* EXPECT
row True True True True
side 0 True True True True
wrap 0,0,142,34 0,34,500,34
defaults 2 ToolStrip top True fill
texts False True True True True
item-drag a2 a3 a1
picked a
docked bottom
bottom True Bottom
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
using System.Forms.Platform;
using April.Ide.Core;
using April.Ide.Designer;

// Tool strips as in Visual Studio: they are docked at the top by default, a container puts the strips of an edge in rows, a strip is dragged to another edge, and the items of a
// strip are dragged to another place.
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

    static void Lay(FormDesignerView view)
    {
        view.Loaded!.Root.LayoutChildren();
        view.Loaded!.Root.Controls[0].LayoutChildren();
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-strips", "null");

        String text = "form F : Window\n{\n    size: 500 x 400\n    ToolStripContainer box (dock: fill)\n    {\n        ToolStrip a (dock: top)\n        {\n            ToolItem a1 (text: \"One\", showIcon: false)\n            ToolItem a2 (text: \"Two\", showIcon: false)\n            ToolItem a3 (text: \"Three\", showIcon: false)\n        }\n        ToolStrip b (dock: top)\n        {\n            ToolItem b1 (text: \"Other\", showIcon: false)\n        }\n        ToolStrip c (dock: left)\n        {\n            ToolItem c1 (text: \"Side\", showIcon: false)\n        }\n        Panel body (dock: fill)\n    }\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        Lay(view);
        FormNode box = view.File!.Forms[0].Children[0];
        ToolStrip a = (ToolStrip)view.Loaded!.ControlOf(box.Children[0])!;
        ToolStrip b = (ToolStrip)view.Loaded!.ControlOf(box.Children[1])!;
        ToolStrip c = (ToolStrip)view.Loaded!.ControlOf(box.Children[2])!;
        Panel body = (Panel)view.Loaded!.ControlOf(box.Children[3])!;

        // the strips of the top are in a row, the one of the side is under them, the content has the rest
        Console.WriteLine("row " + (a.Y == b.Y) + " " + (b.X >= a.X + a.Width) + " " + (a.Width < 500) + " " + (a.Height == b.Height));
        Console.WriteLine("side " + c.X + " " + (c.Y == a.Y + a.Height) + " " + (body.X == c.Width) + " " + (body.Y == c.Y) + " " + (body.Width == 500 - c.Width));

        // a row is closed when the next strip does not fit
        document.Buffer.Replace(document.Text.IndexOf("ToolItem b1 (text: \"Other\""), 0, "ToolItem w1 (text: \"A long long long long long long long long long long long long long long long long text of a button\", showIcon: false)\n            ");
        Lay(view);
        b = (ToolStrip)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0].Children[1])!;
        a = (ToolStrip)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0].Children[0])!;
        Console.WriteLine("wrap " + a.X + "," + a.Y + "," + a.Width + "," + a.Height + " " + b.X + "," + b.Y + "," + b.Width + "," + b.Height);

        // a strip from the toolbox is docked at the top of a form, and a container fills it
        document.Buffer.Replace(0, document.Text.Length, "form G : Window\n{\n    size: 500 x 400\n}\n");
        view.Select(view.File!.Forms[0]);
        view.AddToSelection("ToolStrip");
        view.AddToSelection("ToolStripContainer");
        FormNode form = view.File!.Forms[0];
        Console.WriteLine("defaults " + form.Children.Count + " " + form.Children[0].TypeName + " " + form.Children[0].Property("dock")!.Value.Source + " " + (form.Children[0].Property("x") == null) + " " + form.Children[1].Property("dock")!.Value.Source);

        // a button shows its icon only; the text is shown when the property says so (or when there is no icon)
        document.Buffer.Replace(0, document.Text.Length, "form H : Window\n{\n    size: 300 x 200\n    ToolStrip bar (dock: top)\n    {\n        ToolItem a (icon: Tool, text: \"Alpha\")\n        ToolItem b (icon: Tool, text: \"Beta\", showText: true)\n        ToolItem c (text: \"Gamma\", showIcon: false)\n        ToolItem d (kind: Label, text: \"Delta\")\n    }\n}\n");
        ToolStrip shown = (ToolStrip)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0])!;
        Console.WriteLine("texts " + shown[0].ShowText + " " + shown[1].ShowText + " " + (shown.ItemBounds(0).Width < shown.ItemBounds(1).Width) + " " + (shown.ItemBounds(2).Width > shown.ItemBounds(0).Width) + " " + (shown.ItemBounds(3).Width > shown.ItemBounds(0).Width));

        // the item is dragged to the end of the strip
        document.Buffer.Replace(0, document.Text.Length, text);
        view.Select(view.File!.Forms[0].Children[0].Children[0]);
        Lay(view);
        ToolStripEditor editor = view.Strips;
        FormNode strip = view.File!.Forms[0].Children[0].Children[0];
        view.Select(strip);
        Rectangle? firstAt = editor.BoundsOf(strip.Children[0]);
        Rectangle? lastAt = editor.BoundsOf(strip.Children[2]);
        Rectangle first = firstAt.Value;
        Rectangle last = lastAt.Value;
        editor.OnMouseDown(new MouseEvent(first.X + 3, first.Y + 3, MouseButton.Left, 1, Modifiers.None));
        editor.OnMouseMove(new MouseEvent(first.X + 20, first.Y + 3, MouseButton.Left, 1, Modifiers.None));
        editor.OnMouseMove(new MouseEvent(last.Right + 5, last.Y + 3, MouseButton.Left, 1, Modifiers.None));
        editor.OnMouseUp(new MouseEvent(last.Right + 5, last.Y + 3, MouseButton.Left, 1, Modifiers.None));
        strip = view.File!.Forms[0].Children[0].Children[0];
        Console.WriteLine("item-drag " + strip.Children[0].Name + " " + strip.Children[1].Name + " " + strip.Children[2].Name);

        // the strip is dragged to the bottom of the container
        DesignGlass glass = FindGlass(view)!;
        Lay(view);
        ToolStrip drag = (ToolStrip)view.Loaded!.ControlOf(strip)!;
        Rectangle ab = drag.AbsoluteBounds, gb = glass.AbsoluteBounds;
        Int32 sx = ab.X - gb.X + ab.Width - 4, sy = ab.Y - gb.Y + ab.Height / 2;
        Rectangle cb = view.Loaded!.ControlOf(view.File!.Forms[0].Children[0])!.AbsoluteBounds;
        view.Select(view.File!.Forms[0]);
        glass.OnMouseDown(new MouseEvent(sx, sy, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("picked " + view.Selected!.Name);
        glass.OnMouseMove(new MouseEvent(sx + 5, sy + 40, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(cb.X - gb.X + 200, cb.Y - gb.Y + cb.Height - 8, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(cb.X - gb.X + 200, cb.Y - gb.Y + cb.Height - 8, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("docked " + view.File!.Forms[0].Children[0].Children[0].Property("dock")!.Value.Source);
        Lay(view);
        ToolStrip moved = (ToolStrip)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0].Children[0])!;
        Console.WriteLine("bottom " + (moved.Y > 200) + " " + moved.Dock);
    }
}
