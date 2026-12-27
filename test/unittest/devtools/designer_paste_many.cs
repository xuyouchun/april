/* EXPECT
into-panel True True 3 2 a1 b1
selected 2 a1 b1
undo 0
duplicate True 5 2 a1 b1 True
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

// Several controls are copied and put in another container: the names are made new, and the pasted controls are the selection.
class Program
{
    static List<FormNode> both2(FormDesignerView view)
    {
        List<FormNode> list = new List<FormNode>();
        list.Add(view.File!.Forms[0].Children[0]);
        list.Add(view.File.Forms[0].Children[1]);
        return list;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-paste-many", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n    Label b (text: \"B\", x: 10, y: 50, width: 80, height: 20)\n    Panel p (x: 200, y: 20, width: 150, height: 100)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();

        FormNode form = view.File!.Forms[0];
        List<FormNode> both = new List<FormNode>();
        both.Add(form.Children[0]);
        both.Add(form.Children[1]);
        view.SelectMany(both);
        bool copied = view.CopySelected();

        // the panel is selected: the controls go into it, one edit (one step of the undo), and they are the selection
        view.Select(form.Children[2]);
        bool pasted = view.Paste();
        FormNode panel = view.File!.Forms[0].Children[2];
        Console.WriteLine("into-panel " + copied + " " + pasted + " " + view.File.Forms[0].Children.Count + " " + panel.Children.Count + " " + panel.Children[0].Name + " " + panel.Children[1].Name);
        Console.WriteLine("selected " + view.SelectedNodes().Count + " " + view.SelectedNodes()[0].Name + " " + view.SelectedNodes()[1].Name);
        document.Buffer.Undo();
        Console.WriteLine("undo " + view.File!.Forms[0].Children[2].Children.Count);

        // Ctrl+D: the two are made again in the form (the clipboard keeps what it had)
        view.SelectMany(both2(view));
        bool dup = view.Duplicate();
        Console.WriteLine("duplicate " + dup + " " + view.File!.Forms[0].Children.Count + " " + view.SelectedNodes().Count + " " + view.SelectedNodes()[0].Name + " " + view.SelectedNodes()[1].Name + " " + (Host.GetClipboardText() == "Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\nLabel b (text: \"B\", x: 10, y: 50, width: 80, height: 20)"));
    }
}
