/* EXPECT
shown True Settings 3
selected form
selected-null form
pick Label name
caret Button ok
moved Button ok (text: "OK", x: 15, y: 47, width: 80, height:
resized Button ok (text: "OK", x: 15, y: 47, width: 90, height: 
handles 8 {X=10, Y=10, Width=55, Height=50}
form-fixed False
undo-resize Button ok (text: "OK", x: 15, y: 47, width: 80, height:
undo-move Button ok (text: "OK", x: 10, y: 40, width: 80, height:
armed Label
dropped 4 Label 300 200 "Label" armed []
undo-drop 3
defaults |text: "Button", x: 3, y: 4, width: 80, height: 26
changed Label name (text: "Changed", 
title Changed
property Label name (text: "Changed", x: 10, y: 10, width: 80, height: 20, tag: 1)
added 4 Label Button TextBox Button
deleted 3 Label Button TextBox
body 1
error True True
lines 11
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.Ide.Core;
using April.Ide.Designer;

// The designer view of a .form file: the form that the text describes, the selection (a click, the caret), and the edits that go to the text.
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

    static String Names(FormNode form)
    {
        String s = "";
        for (Int32 i = 0; i < form.Children.Count; i++)
            s += " " + form.Children[i].TypeName;
        return s.Trim();
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-view", "null");

        String text = "form MainForm : Window\n{\n    title: \"Settings\"\n    size: 400 x 300\n    Label name (text: \"Name\", x: 10, y: 10, width: 80, height: 20)\n    Button ok (text: \"OK\", x: 10, y: 40, width: 80, height: 24)\n    TextBox box (x: 100, y: 10, width: 100, height: 20)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        TextBox code = new TextBox(document.Buffer);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.SnapGrid = 0;
        view.Guides = false;
        Int32 ox = view.ClientOrigin.X, oy = view.ClientOrigin.Y;

        Console.WriteLine("shown " + (view.Loaded != null) + " " + view.Loaded!.Title + " " + view.File!.Forms[0].Children.Count);
        Console.WriteLine("selected " + (view.Selected == view.File.Forms[0] ? "form" : "other"));
        view.Select(view.File.Forms[0].Children[1]);
        view.Select(null);
        Console.WriteLine("selected-null " + (view.Selected == view.File.Forms[0] ? "form" : "other"));

        // a click on the label: the form is at (12, 12) in the glass, the label at (10, 10) in it
        view.PickAt(ox + 10 + 5, oy + 10 + 5);
        Console.WriteLine("pick " + view.Selected!.TypeName + " " + view.Selected.Name);

        view.Select(view.File!.Forms[0].Children[1]);
        Console.WriteLine("caret " + view.Selected!.TypeName + " " + view.Selected.Name);

        // the mouse moves and resizes the control: the text has its x, y, width and height
        DesignGlass glass = FindGlass(view)!;
        glass.OnMouseDown(new MouseEvent(ox + 15, oy + 45, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + 20, oy + 52, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(ox + 20, oy + 52, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("moved " + document.Text.Substring(document.Text.IndexOf("Button ok"), 55));
        glass.OnMouseDown(new MouseEvent(ox + 95, oy + 71, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + 105, oy + 77, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(ox + 105, oy + 77, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("resized " + document.Text.Substring(document.Text.IndexOf("Button ok"), 56));
        Console.WriteLine("handles " + (DesignGlass.Resized(new Rectangle(10, 10, 50, 50), 0, 100, 100).Width) + " " + DesignGlass.Resized(new Rectangle(10, 10, 50, 50), 3, 5, 9));
        view.Select(view.File!.Forms[0]);
        Console.WriteLine("form-fixed " + view.CanMove(view.File.Forms[0]));

        // the move and the resize are one step of the undo each
        document.Buffer.Undo();
        Console.WriteLine("undo-resize " + document.Text.Substring(document.Text.IndexOf("Button ok"), 55));
        document.Buffer.Undo();
        Console.WriteLine("undo-move " + document.Text.Substring(document.Text.IndexOf("Button ok"), 55));
        document.Buffer.Redo();
        document.Buffer.Redo();

        // the toolbox: a tool is chosen, a click on the form puts the control there (the form is at 12, 12), it is selected, and one undo takes it back
        view.Arm("Label");
        Console.WriteLine("armed " + view.Armed);
        glass.OnMouseDown(new MouseEvent(ox + 300, oy + 200, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("dropped " + view.File!.Forms[0].Children.Count + " " + view.Selected!.TypeName + " " + view.Selected.Property("x")!.Value.Source + " " + view.Selected.Property("y")!.Value.Source + " " + view.Selected.Property("text")!.Value.Source + " armed [" + view.Armed + "]");
        document.Buffer.Undo();
        Console.WriteLine("undo-drop " + view.File!.Forms[0].Children.Count);
        Console.WriteLine("defaults " + FormDesignerView.DefaultsOf("Grid", false, 0, 0) + "|" + FormDesignerView.DefaultsOf("Button", true, 3, 4));

        // a value is changed: the text is
        view.Select(view.File!.Forms[0].Children[0]);
        view.ChangeValue(view.Selected!.Properties[0], "\"Changed\"");
        Console.WriteLine("changed " + document.Text.Substring(document.Text.IndexOf("Label name"), 29));
        Console.WriteLine("title " + view.Loaded!.Controls[1].Text);

        // a property is added
        view.AddProperty(view.Selected!, "tag: 1");
        Console.WriteLine("property " + document.Text.Substring(document.Text.IndexOf("Label name"), 73));

        // a control is added to the form, and one is deleted
        view.AddChild(view.File.Forms[0], "Button");
        Console.WriteLine("added " + view.File.Forms[0].Children.Count + " " + Names(view.File.Forms[0]));
        view.DeleteNode(view.File.Forms[0].Children[3]);
        Console.WriteLine("deleted " + view.File.Forms[0].Children.Count + " " + Names(view.File.Forms[0]));

        // a control that has no body gets one
        view.AddChild(view.File.Forms[0].Children[0], "Label");
        Console.WriteLine("body " + view.File.Forms[0].Children[0].Children.Count);

        // an error in the text: the form stays, the error is told
        document.Buffer.Replace(0, 4, "fom ");
        Console.WriteLine("error " + (view.File == null) + " " + (view.Loaded != null));
        Console.WriteLine("lines " + document.Text.Split('\n').Length);
    }
}
