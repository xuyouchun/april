/* EXPECT
menu Rename True
before a
start True a
typed b2
bad-name False
status-bad True
renamed True b2
file True
escape False
none False
form-no False
component-start True tick
component-renamed True tick2
component-bad False
component-escape True
*/

import System;
import System.Forms;
import System.Drawing;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.Forms;
using System.Drawing;
using April.Ide.Core;
using April.Ide.Designer;

// The name of a control is changed on the form: F2 or the menu of the right button types it in place.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-rename", "null");

        String text = "form F : Window\n{\n    size: 300 x 200\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n    Label c (text: \"C\", x: 10, y: 40, width: 80, height: 20)\n    Timer tick (interval: 500)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();

        FormNode form = view.File!.Forms[0];
        view.Select(form.Children[0]);
        view.UpdateMenu();
        Console.WriteLine("menu Rename " + view.IsRenameEnabled);
        Console.WriteLine("before " + form.Children[0].Name);

        view.Rename();
        Console.WriteLine("start " + view.IsRenaming + " " + view.RenameBox.Text);
        view.RenameBox.Text = "b2";
        Console.WriteLine("typed " + view.RenameBox.Text);

        // a name that another control has, or that is not a name
        view.RenameBox.Text = "c";
        view.CommitRename();
        Console.WriteLine("bad-name " + (view.File!.Forms[0].Children[0].Name == "c"));
        Console.WriteLine("status-bad " + (view.StatusText.Length > 0));

        view.Rename();
        view.RenameBox.Text = "b2";
        view.CommitRename();
        Console.WriteLine("renamed " + (view.File!.Forms[0].Children[0].Name == "b2") + " " + view.File!.Forms[0].Children[0].Name);
        Console.WriteLine("file " + document.Text.Contains("Label b2 ("));

        view.Rename();
        view.RenameBox.Text = "zzz";
        view.CancelRename();
        Console.WriteLine("escape " + document.Text.Contains("zzz"));

        view.Select(null);
        view.Rename();
        Console.WriteLine("none " + view.IsRenaming);

        view.Select(view.File!.Forms[0]);
        view.Rename();
        Console.WriteLine("form-no " + view.IsRenaming);

        // a component is renamed in the tray
        view.Select(view.File!.Forms[0].Children[2]);
        view.Rename();
        Console.WriteLine("component-start " + view.Tray.IsRenaming + " " + view.Tray.RenameBox.Text);
        view.Tray.RenameBox.Text = "tick2";
        view.Tray.CommitRename();
        Console.WriteLine("component-renamed " + document.Text.Contains("Timer tick2 (") + " " + view.File!.Forms[0].Children[2].Name);
        view.Rename();
        view.Tray.RenameBox.Text = "c";
        view.Tray.CommitRename();
        Console.WriteLine("component-bad " + document.Text.Contains("Timer c ("));
        view.Rename();
        view.Tray.RenameBox.Text = "zzz";
        view.Tray.CancelRename();
        Console.WriteLine("component-escape " + !document.Text.Contains("zzz"));
    }
}
