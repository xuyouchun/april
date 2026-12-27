/* EXPECT
parent Panel p
parent-self Form
into-empty True 2 0
text-ok True
x-y x: 30, y: 20,
undo 2 0
into-full True 2 b
nested-path a
back True 3
indent True
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Drawing;
using System.Forms;
using April.Ide.Core;
using April.Ide.Designer;

// A control goes into another container: the text is cut and put in one edit, with the indent of the new place.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-move", "null");

        String text = "form F : Window\n{\n    size: 400 x 400\n    Panel p (x: 100, y: 100, width: 200, height: 150)\n    Panel q (x: 10, y: 300, width: 100, height: 80)\n    {\n        Label b (text: \"B\", x: 1, y: 2, width: 20, height: 10)\n    }\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        TextBox code = new TextBox(document.Buffer);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();

        FormNode form = view.File!.Forms[0];
        FormNode a = form.Children[2];
        // the form is at (12, 12): the point (150, 150) of the form is over the panel p
        FormNode? target = view.DropParent(a, 12 + 150, 12 + 150);
        Console.WriteLine("parent " + target!.TypeName + " " + target.Name);
        Console.WriteLine("parent-self " + (view.DropParent(a, 12 + 20, 12 + 20)!.IsForm ? "Form" : "other"));

        Console.WriteLine("into-empty " + view.MoveTo(a, form.Children[0], 0, 12 + 130, 12 + 120) + " " + view.File!.Forms[0].Children.Count + " " + (view.File.Forms[0].Children[0].Children.Count - 1));
        String now = document.Text;
        Console.WriteLine("text-ok " + now.Contains("Panel p (x: 100, y: 100, width: 200, height: 150) {\n        Label a (text: \"A\", x: 30, y: 20"));
        Console.WriteLine("x-y " + now.Substring(now.IndexOf("x: 30"), 13));
        document.Buffer.Undo();
        Console.WriteLine("undo " + (view.File!.Forms[0].Children.Count - 1) + " " + view.File.Forms[0].Children[0].Children.Count);

        form = view.File.Forms[0];
        Console.WriteLine("into-full " + view.MoveTo(form.Children[2], form.Children[1], 1, -1, -1) + " " + view.File!.Forms[0].Children[1].Children.Count + " " + view.File.Forms[0].Children[1].Children[0].Name);
        Console.WriteLine("nested-path " + view.Selected!.Name);
        FormNode moved = view.File.Forms[0].Children[1].Children[1];
        Console.WriteLine("back " + view.MoveTo(moved, view.File.Forms[0], 0, -1, -1) + " " + view.File.Forms[0].Children.Count);
        Console.WriteLine("indent " + document.Text.Contains("\n    Label a ("));
    }
}
