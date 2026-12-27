/* EXPECT
invisible True
cursor SizeNWSE
cursor-none Arrow
frame 2 a b
moved True True 2
undo True True
group cursor SizeNWSE
group resized True True
group undo True True 2
shift-out 1 a
shift-in 2 a b
shift-main 1 b
select-all 3 b
select-all-form 3 a
copy True True 4 1
deleted 1 c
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

// A frame drawn on the form selects the controls that it touches; they move, are deleted and copied together. A control that is not visible is still seen in the designer,
// and the pointer over a handle shows the way that it resizes.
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
        Application.Initialize("designer-marquee", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n    Label b (text: \"B\", x: 10, y: 50, width: 80, height: 20)\n    Label c (text: \"C\", x: 200, y: 200, width: 50, height: 20, visible: false)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        Int32 ox = view.ClientOrigin.X, oy = view.ClientOrigin.Y;
        DesignGlass glass = FindGlass(view)!;

        FormNode form = view.File!.Forms[0];
        Console.WriteLine("invisible " + view.Loaded!.ControlOf(form.Children[2])!.Visible);

        view.Select(form.Children[0]);
        glass.OnMouseMove(new MouseEvent(ox + 90, oy + 30, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("cursor " + glass.Cursor);
        glass.OnMouseMove(new MouseEvent(ox + 50, oy + 15, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("cursor-none " + glass.Cursor);

        view.Select(form);
        glass.OnMouseDown(new MouseEvent(ox + 300, oy + 150, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + 5, oy + 5, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(ox + 5, oy + 5, MouseButton.Left, 1, Modifiers.None));
        Int32 count = view.SelectedNodes().Count;
        Console.WriteLine("frame " + count + " " + view.SelectedNodes()[0].Name + " " + view.SelectedNodes()[1].Name);

        glass.OnMouseDown(new MouseEvent(ox + 20, oy + 15, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + 50, oy + 25, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(ox + 50, oy + 25, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("moved " + document.Text.Contains("Label a (text: \"A\", x: 40, y: 24") + " " + document.Text.Contains("Label b (text: \"B\", x: 40, y: 64") + " " + view.SelectedNodes().Count);
        document.Buffer.Undo();
        Console.WriteLine("undo " + document.Text.Contains("x: 10, y: 10") + " " + document.Text.Contains("x: 10, y: 50"));

        glass.OnMouseMove(new MouseEvent(ox + 90, oy + 70, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("group cursor " + glass.Cursor);
        glass.OnMouseDown(new MouseEvent(ox + 90, oy + 70, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + 130, oy + 100, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(ox + 130, oy + 100, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("group resized " + document.Text.Contains("Label a (text: \"A\", x: 10, y: 10, width: 118, height: 31)") + " " + document.Text.Contains("Label b (text: \"B\", x: 10, y: 72, width: 118, height: 31)"));
        document.Buffer.Undo();
        Console.WriteLine("group undo " + document.Text.Contains("Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)") + " " + document.Text.Contains("Label b (text: \"B\", x: 10, y: 50, width: 80, height: 20)") + " " + view.SelectedNodes().Count);

        // the shift key takes a control out of the selection, and puts it in again
        glass.OnMouseDown(new MouseEvent(ox + 20, oy + 55, MouseButton.Left, 1, Modifiers.Shift));
        Console.WriteLine("shift-out " + view.SelectedNodes().Count + " " + view.SelectedNodes()[0].Name);
        glass.OnMouseDown(new MouseEvent(ox + 20, oy + 55, MouseButton.Left, 1, Modifiers.Shift));
        Console.WriteLine("shift-in " + view.SelectedNodes().Count + " " + view.SelectedNodes()[0].Name + " " + view.SelectedNodes()[1].Name);
        glass.OnMouseDown(new MouseEvent(ox + 20, oy + 15, MouseButton.Left, 1, Modifiers.Shift));
        Console.WriteLine("shift-main " + view.SelectedNodes().Count + " " + view.SelectedNodes()[0].Name);

        // Ctrl+A: the controls of the container of the selected one
        view.Select(view.File!.Forms[0].Children[1]);
        glass.OnKeyDown(new KeyEvent(Key.A, Modifiers.Control, false));
        Console.WriteLine("select-all " + view.SelectedNodes().Count + " " + view.SelectedNodes()[0].Name);
        view.Select(view.File.Forms[0]);
        glass.OnKeyDown(new KeyEvent(Key.A, Modifiers.Control, false));
        Console.WriteLine("select-all-form " + view.SelectedNodes().Count + " " + view.SelectedNodes()[0].Name);
        view.Select(view.File.Forms[0].Children[1]);

        bool copied = view.CopySelected();
        bool pasted = view.Paste();
        Console.WriteLine("copy " + copied + " " + pasted + " " + view.File!.Forms[0].Children.Count + " " + view.SelectedNodes().Count);
        document.Buffer.Undo();
        List<FormNode> both = new List<FormNode>();
        both.Add(view.File!.Forms[0].Children[0]);
        both.Add(view.File.Forms[0].Children[1]);
        view.SelectMany(both);
        view.DeleteSelected();
        Console.WriteLine("deleted " + view.File!.Forms[0].Children.Count + " " + view.File.Forms[0].Children[0].Name);
    }
}
