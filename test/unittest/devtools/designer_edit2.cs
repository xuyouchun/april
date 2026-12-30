/* EXPECT
design-mode True True
preview theme True
guide snapped 100 True
guide none 53
copy True
paste True 5 Label
paste names a a1 True
paste moved x: 26
paste-container GroupBox True
cut 4
split drag True 4
split text True
hint True
drop 5 Label
drop outside False 5
events 5
event add onClick: ok_Click
code written True True 4
handler again True
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Controls;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Controls;
using April.DevTools.Languages;
using April.Ide.Core;
using April.Ide.Designer;

class Program
{
    static DesignGlass? FindIn(Control c)
    {
        for (Int32 i = 0; i < c.Controls.Count; i++)
        {
            if (c.Controls[i] is DesignGlass)
                return (DesignGlass)c.Controls[i];

            DesignGlass? g = FindIn(c.Controls[i]);
            if (g != null)
                return g;
        }

        return null;
    }

    static FormDesignerView Make(String text)
    {
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        return view;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-edit2", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n    Button ok (text: \"OK\", x: 100, y: 60, width: 80, height: 26)\n    GroupBox g (text: \"G\", x: 200, y: 100, width: 150, height: 100)\n    SplitContainer s (x: 10, y: 200, width: 300, height: 80)\n}\n";
        FormDesignerView view = Make(text);
        view.SnapGrid = 0;
        DesignGlass glass = FindIn(view)!;
        Int32 ox = view.ClientOrigin.X, oy = view.ClientOrigin.Y;

        Console.WriteLine("design-mode " + view.Loaded!.Root.DesignMode + " " + view.Loaded.Controls[1].DesignMode);
        Console.WriteLine("preview theme " + (view.Loaded.Root.ThemeOverride != null && view.Loaded.Controls[1].Theme == view.Loaded.Root.ThemeOverride));

        // the guides: a control that is near the line of another goes to it
        FormNode form = view.File!.Forms[0];
        List<Int32> gx = new List<Int32>(), gy = new List<Int32>();
        Rectangle r = view.AlignGuides(form.Children[0], new Rectangle(103, 10, 80, 20), -1, gx, gy);
        Console.WriteLine("guide snapped " + 100 + " " + (r.X == 100 && gx.Count > 0));
        gx.Clear();
        gy.Clear();
        r = view.AlignGuides(form.Children[0], new Rectangle(140, 53, 80, 26), -1, gx, gy);
        Console.WriteLine("guide none " + r.Y);

        // copy and paste
        view.Select(form.Children[0]);
        Console.WriteLine("copy " + view.CopySelected());
        Boolean pasted = view.Paste();
        Console.WriteLine("paste " + pasted + " " + view.File!.Forms[0].Children.Count + " " + view.Selected!.TypeName);
        Console.WriteLine("paste names " + view.File.Forms[0].Children[0].Name + " " + view.Selected.Name + " " + (view.File.Forms[0].Children[0].Name != view.Selected.Name));
        String t = view.File.Forms[0].Children[view.File.Forms[0].Children.Count - 1].Properties.Count > 0 ? view.Selected.Property("x")!.Value.Source : "";
        Console.WriteLine("paste moved x: " + t);

        // into a container
        view.Select(view.File.Forms[0].Children[2]);
        Boolean into = view.Paste();
        Console.WriteLine("paste-container " + view.File.Forms[0].Children[2].TypeName + " " + (into && view.File.Forms[0].Children[2].Children.Count == 1));
        view.Select(view.File.Forms[0].Children[0]);
        view.CutSelected();
        Console.WriteLine("cut " + view.File.Forms[0].Children.Count);

        // the bar of the split container is dragged in the designer
        FormNode split = view.File.Forms[0].Children[2];
        Control splitControl = view.Loaded!.ControlOf(split)!;
        Rectangle sb = splitControl.Bounds;
        Int32 bar = ((SplitContainer)splitControl).SplitterDistance + 1;
        glass.OnMouseDown(new MouseEvent(ox + sb.X + bar, oy + sb.Y + 10, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + sb.X + bar + 40, oy + sb.Y + 10, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(ox + sb.X + bar + 40, oy + sb.Y + 10, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("split drag " + (view.Selected == view.File.Forms[0].Children[2]) + " " + view.File.Forms[0].Children.Count);
        Console.WriteLine("split text " + (view.File.Forms[0].Children[2].Property("splitterDistance") != null));

        // a control from the toolbox is dragged over the form
        Rectangle g = glass.AbsoluteBounds;
        view.HintFromToolbox("Label", g.X + ox + 20, g.Y + oy + 20);
        Console.WriteLine("hint " + (glass.Hint != null));
        view.SetArmed("Label");
        Boolean dropped = view.DropFromToolbox("Label", g.X + ox + 20, g.Y + oy + 20);
        Console.WriteLine("drop " + view.File.Forms[0].Children.Count + " " + view.Selected!.TypeName);
        Console.WriteLine("drop outside " + view.DropFromToolbox("Label", g.X - 50, g.Y - 50) + " " + view.File.Forms[0].Children.Count);

        // the events
        FormNode okNode = view.File.Forms[0].Children[0];
        view.Select(okNode);
        Console.WriteLine("events " + FormEvents.For("Button", false).Count);
        String code = "";
        String opened = "";
        EditorHost.TextEditor = (String path, Func<String, String> change) => { code = change("partial class F\n{\n}\n"); return true; };
        String handler = view.ActivateEvent(okNode, "Click");
        Console.WriteLine("event add onClick: " + view.File.Forms[0].Children[0].Property("onClick")!.Value.Source);
        Console.WriteLine("code written " + code.Contains("void ok_Click()") + " " + code.Contains("partial class F") + " " + FormEvents.LineOf(code, "ok_Click") + "");
        Console.WriteLine("handler again " + (FormEvents.AddHandler(code, "ok_Click", Languages.ForName("csharp")!) == code) + "");
    }
}
