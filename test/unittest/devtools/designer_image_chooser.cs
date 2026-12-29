/* EXPECT
buttons icon image True
groups 3 Tool True
not-image False False
file True True 0 2
applied True True True
loaded 0 True
shown 1 logo
project-none False
applied True True
project True True AppResources
loaded 0 True
third 2 logo
form-names 1 logo
preview True True
form-ref True False
icon True False
ToolItem one (icon: Run, tip: "One")
    }
}

cleared False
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
using System.IO;
using April.Ide.Core;
using April.Ide.Designer;

// The dialog "Select Resource": a picture comes from a file (kept in the resources of the form or of the project, made when they are not there), from the resources of the form,
// from the ones of the project, or from the icons of the library.
class Program
{
    static FormNode Item(FormDesignerView view) => view.File!.Forms[0].Children[0].Children[0];

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-chooser", "null");

        String dir = Path.GetFullPath("designer_chooser");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        String png = Path.Combine(dir, "logo.png");
        File.WriteAllBytes(png, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAEUlEQVR4nGP4z8DwH4QZYAwAR8oH+WdZbrcAAAAASUVORK5CYII="));
        File.WriteAllText(Path.Combine(dir, "note.png"), "not an image");
        File.WriteAllText(Path.Combine(dir, "App.project"), "<project>\n    <name>App</name>\n    <files>\n        <file>\n            <path>*.form</path>\n        </file>\n    </files>\n</project>\n");
        String formPath = Path.Combine(dir, "MainForm.form");
        File.WriteAllText(formPath, "form MainForm : Window\n{\n    size: 300 x 200\n    ToolStrip bar (dock: top)\n    {\n        ToolItem one (icon: Tool, tip: \"One\")\n    }\n}\n");
        Document document = Document.Open(formPath);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.Select(Item(view));

        // the properties of the item: the icon has the button of the dialog, the image is a picture
        List<PropertyItem> items = view.Properties.GetItems();
        String buttons = "";
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Button.Length > 0 && !items[i].IsEvent)
                buttons += items[i].Key + " ";

        Console.WriteLine("buttons " + buttons.Trim() + " " + FormDesignerView.IsPictureKey("Icon"));

        // the dialog: four groups, the icon of the item is the one that is shown
        ImageChooserWindow window = view.MakeChooser(Item(view), null);
        Console.WriteLine("groups " + window.SelectedGroup + " " + window.SelectedName + " " + (window.Names.Count > 50));
        window.ChooseGroup(FormDesignerView.GroupFile);
        Console.WriteLine("not-image " + window.ChooseFile(Path.Combine(dir, "note.png")) + " " + window.HasChoice);

        // a file goes to the resources of the form (they are made)
        Console.WriteLine("file " + window.ChooseFile(png) + " " + window.HasChoice + " " + window.Place + " " + window.Preview.Image!.Width);
        Console.WriteLine("applied " + view.ApplyChoice(Item(view), window) + " " + document.Text.Contains("image: @logo") + " " + File.Exists(view.ResPath));
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + (((ToolStrip)view.Loaded.ControlOf(view.File!.Forms[0].Children[0])!)[0].Image != null));

        // a file goes to the resources of the project (the file is made, and the project has it)
        view.Select(Item(view));
        ImageChooserWindow second = view.MakeChooser(Item(view), null);
        Console.WriteLine("shown " + second.SelectedGroup + " " + second.SelectedName);
        second.ChooseGroup(FormDesignerView.GroupFile);
        second.ChooseFile(png);
        second.Place = 1;
        Console.WriteLine("project-none " + File.Exists(Path.Combine(Path.Combine(dir, "Properties"), "Resources.res")));
        Console.WriteLine("applied " + view.ApplyChoice(Item(view), second) + " " + document.Text.Contains("image: @AppResources.logo"));
        Console.WriteLine("project " + File.Exists(Path.Combine(Path.Combine(dir, "Properties"), "Resources.res")) + " " + File.ReadAllText(Path.Combine(dir, "App.project")).Contains("Properties/*.res") + " " + view.ReadProjectRes().ClassName);
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + (((ToolStrip)view.Loaded.ControlOf(view.File!.Forms[0].Children[0])!)[0].Image != null));

        // the resources of the form and of the project are listed, and chosen
        view.Select(Item(view));
        ImageChooserWindow third = view.MakeChooser(Item(view), null);
        Console.WriteLine("third " + third.SelectedGroup + " " + third.SelectedName);
        third.ChooseGroup(FormDesignerView.GroupForm);
        Console.WriteLine("form-names " + third.Names.Count + " " + third.Names[0]);
        third.ChooseName(0);
        Console.WriteLine("preview " + (third.Preview.Image != null) + " " + third.HasChoice);
        view.ApplyChoice(Item(view), third);
        Console.WriteLine("form-ref " + document.Text.Contains("image: @logo") + " " + document.Text.Contains("@AppResources"));

        // an icon of the library takes the image away
        ImageChooserWindow fourth = view.MakeChooser(Item(view), null);
        fourth.ChooseGroup(FormDesignerView.GroupIcons);
        for (Int32 i = 0; i < fourth.Names.Count; i++)
            if (fourth.Names[i] == "Run")
                fourth.ChooseName(i);

        view.ApplyChoice(Item(view), fourth);
        Console.WriteLine("icon " + document.Text.Contains("icon: Run") + " " + document.Text.Contains("image:"));
        Console.WriteLine(document.Text.Substring(document.Text.IndexOf("ToolItem")));

        // the picture is taken away
        view.UseImage(Item(view), "@logo");
        view.ClearImage(Item(view));
        Console.WriteLine("cleared " + document.Text.Contains("image:"));
    }
}
