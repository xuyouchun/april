/* EXPECT
res-none False
added logo
res-text True
entries 1 logo image base64
image 2 2
bound True
loaded True 2 0
again logo2
names logo logo2
remove-missing False
remove True 1 True
removed 1
free logo2
string hi "there"
not-image 
*/

import System;
import System.Drawing;
import System.Forms;
import System.Resources;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Drawing;
using System.Forms;
using System.IO;
using April.Ide.Core;
using April.Ide.Designer;

// The resources of a form: the res file beside the form file, the image that a PictureBox shows.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-res", "null");

        String dir = Path.GetFullPath("designer_res");
        Directory.CreateDirectory(dir);
        String formPath = Path.Combine(dir, "MainForm.form");
        String png = Path.Combine(dir, "logo.png");
        File.WriteAllBytes(png, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAEUlEQVR4nGP4z8DwH4QZYAwAR8oH+WdZbrcAAAAASUVORK5CYII="));
        File.WriteAllText(Path.Combine(dir, "note.png"), "not an image");

        File.WriteAllText(formPath, "form MainForm : Window\n{\n    title: \"R\"\n    size: 300 x 200\n    PictureBox pic (x: 10, y: 10, width: 50, height: 50)\n}\n");
        Document document = Document.Open(formPath);
        TextBox code = new TextBox(document.Buffer);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();

        Console.WriteLine("res-none " + File.Exists(view.ResPath));
        view.Select(view.File!.Forms[0].Children[0]);
        string added = view.AddImage(png);
        Console.WriteLine("added " + added);

        String res = File.ReadAllText(view.ResPath);
        Console.WriteLine("res-text " + res.StartsWith("resources MainForm"));
        ResFile file = view.ReadRes();
        Console.WriteLine("entries " + file.Entries.Count + " " + file.Entries[0].Name + " " + file.Entries[0].Kind + " " + file.Entries[0].Encoding);
        Bitmap? image = file.GetImage("logo");
        Console.WriteLine("image " + image!.Width + " " + image.Height);

        // the text of the form has the resource, and the control shows it
        String text = document.Text;
        Console.WriteLine("bound " + text.Contains("image: @logo)"));
        PictureBox box = (PictureBox)view.Loaded!.Controls[1];
        Console.WriteLine("loaded " + (box.Image != null) + " " + (box.Image == null ? 0 : box.Image.Width) + " " + view.Loaded.Problems.Count);

        // a second one has another name
        string again = view.AddImage(png);
        Console.WriteLine("again " + again);
        Console.WriteLine("names " + String.Join(" ", view.ReadRes().Names("image")));

        Console.WriteLine("remove-missing " + view.RemoveResource("nothing"));
        bool removedOk = view.RemoveResource("logo2");
        Console.WriteLine("remove " + removedOk + " " + view.Loaded!.Problems.Count + " " + (((PictureBox)view.Loaded.Controls[1]).Image == null));
        Console.WriteLine("removed " + view.ReadRes().Entries.Count);
        Console.WriteLine("free " + view.ReadRes().FreeName("logo2"));

        File.WriteAllText(view.ResPath, view.ReadRes().AddString("hi", "there"));
        ResFile s = view.ReadRes();
        Console.WriteLine("string " + s.Find("hi")!.Name + " \"" + s.GetString("hi") + "\"");
        Console.WriteLine("not-image " + view.AddImage(Path.Combine(dir, "note.png")));

        Directory.Delete(dir, true);
    }
}
