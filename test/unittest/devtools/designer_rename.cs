/* EXPECT
loaded 2
can ok-> accept True status False 1x False
refused (no compile) False
renamed True
form Button accept|Label status
code accept.Text + status.Text|ok:false
same-name after Ok->OK on a case-sensitive language True
languages True False True False
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;
import April.DevTools.Controls;
import April.DevTools.Languages;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.IO;
using April.Ide.Core;
using April.Ide.Designer;
using April.DevTools.Controls;
using April.DevTools.Languages;

// Renaming a node in the property grid changes the code of the form (`F.form.cs`) too: every use of the variable, found by the compiler. A code that does not compile
// is not touched.
class Program
{
    static PropertyItem? Find(List<PropertyItem> items, String key)
    {
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == key)
                return items[i];

        return null;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-rename", "null");

        String dir = Path.GetFullPath("april_rename_test");
        Directory.CreateDirectory(dir);
        String formPath = dir + "/F.form", codePath = dir + "/F.form.cs";
        File.WriteAllText(dir + "/F.project", "<?xml version=\"1.0\" encoding=\"utf-8\" ?>\n<project>\n<name>RenameApp</name>\n<type>library</type>\n<imports><import>System.Forms</import></imports>\n<files><file><path>*.cs</path></file><file><path>*.form</path></file></files>\n</project>\n");
        File.WriteAllText(formPath, "form F : Window\n{\n    size: 400 x 300\n    Button ok (text: \"OK\", x: 10, y: 10, width: 80, height: 26)\n    Label status (text: \"x\", x: 10, y: 50, width: 80, height: 20)\n}\n");
        String good = "using System;\nusing System.Forms;\n\npublic partial class F\n{\n    public String Info() { return ok.Text + status.Text; }\n    void Poke() { ok.Enabled = false; }\n}\n";
        File.WriteAllText(codePath, good);

        EditorHost.TextEditor = (String path, Func<String, String> change) =>
        {
            if (!File.Exists(path))
                return false;
            File.WriteAllText(path, change(File.ReadAllText(path)));
            return true;
        };

        Document document = Document.Open(formPath);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        Console.WriteLine("loaded " + view.File!.Forms[0].Children.Count);

        FormNode ok = view.File!.Forms[0].Children[0];
        Console.WriteLine("can ok-> accept " + view.CanRename(ok, "accept") + " status " + view.CanRename(ok, "status") + " 1x " + view.CanRename(ok, "1x"));

        // the code does not compile: nothing is changed
        File.WriteAllText(codePath, good + "class Broken { void M() { Int32 x = ; } }\n");
        Console.WriteLine("refused (no compile) " + view.RenameNode(ok, "accept"));
        File.WriteAllText(codePath, good);

        Console.WriteLine("renamed " + view.RenameNode(view.File!.Forms[0].Children[0], "accept"));
        String form = document.Text;
        Console.WriteLine("form " + (form.IndexOf("Button accept") >= 0 ? "Button accept" : "?") + "|" + (form.IndexOf("Label status") >= 0 ? "Label status" : "?"));
        String code = File.ReadAllText(codePath);
        Console.WriteLine("code " + (code.IndexOf("accept.Text + status.Text") >= 0 ? "accept.Text + status.Text" : "?") + "|ok:" + (code.IndexOf("ok.") >= 0 ? "true" : "false"));
        Console.WriteLine("same-name after Ok->OK on a case-sensitive language " + view.CanRename(view.File!.Forms[0].Children[0], "Accept"));
        LanguageSupport vb = Languages.ForExtension(".vb")!, cs = Languages.ForExtension(".cs")!;
        Console.WriteLine("languages " + vb.SameName("Ok", "ok") + " " + cs.SameName("Ok", "ok") + " " + cs.IsValidName("accept_2") + " " + cs.IsValidName("class"));
        Directory.Delete(dir, true);
    }
}
