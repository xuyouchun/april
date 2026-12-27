/* EXPECT
empty 0 0 resources
add-image logo 1
shown logo 2 2
add-text hello 2
text hello "Hi \"there\""
second logo2 3
remove True 2
remove-none False
selected logo2
undo 3
missing-block True
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Forms;
using April.Ide.Core;
using April.Ide.Designer;

// The editor of resources of a .res file: the list, the preview, and the edits (one step of the undo each) of the text of the document.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("res-editor", "null");

        String dir = Path.GetFullPath("april_res_editor_test");
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(dir + "/logo.png", Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAEUlEQVR4nGP4z8DwH4QZYAwAR8oH+WdZbrcAAAAASUVORK5CYII="));
        File.WriteAllText(dir + "/F.form.res", "resources F\n{\n}\n");

        Document document = Document.Open(dir + "/F.form.res");
        ResEditorView view = new ResEditorView(document);
        view.SetBounds(0, 0, 800, 500);
        view.LayoutChildren();
        Console.WriteLine("empty " + view.Names().Count + " " + view.File.Entries.Count + " " + view.Status.Substring(2));

        Console.WriteLine("add-image " + view.AddImage(dir + "/logo.png") + " " + view.Names().Count);
        Console.WriteLine("shown " + view.Selected + " " + view.Image!.Width + " " + view.Image.Height);
        Console.WriteLine("add-text " + view.AddText("hello", "Hi \"there\"") + " " + view.Names().Count);
        Console.WriteLine("text " + view.Selected + " \"" + view.Value + "\"");
        Console.WriteLine("second " + view.AddImage(dir + "/logo.png") + " " + view.Names().Count);
        Console.WriteLine("remove " + view.Remove("logo") + " " + view.Names().Count);
        Console.WriteLine("remove-none " + view.Remove("nothing"));
        Console.WriteLine("selected " + view.Selected);
        document.Buffer.Undo();
        Console.WriteLine("undo " + view.Names().Count);

        document.Buffer.Replace(0, document.Text.Length, "nothing here\n");
        Console.WriteLine("missing-block " + view.Status.Contains("no `resources`"));
    }
}
