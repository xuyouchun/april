/* EXPECT
form True
code False
*/

import System;
import System.Forms;
import April.DevTools.Settings;
import April.Ide.Core;
import April.Ide.Editor;
import April.Ide.Designer;

using System;
using System.IO;
using System.Forms;
using April.DevTools.Settings;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Designer;

// The view of a document has the designer beside the code when the file is a .form file (DocumentCompanions).
class Program
{
    static Boolean HasDesigner(Control c)
    {
        if (c is FormDesignerView)
            return true;

        for (Int32 i = 0; i < c.Controls.Count; i++)
            if (HasDesigner(c.Controls[i]))
                return true;

        return false;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-companion", "null");
        FormDesigner.Register();

        String dir = Path.GetFullPath("april_companion_test");
        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/A.form", "form A : Window\n{\n    title: \"x\"\n}\n");
        File.WriteAllText(dir + "/a.cs", "class A {}\n");

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/settings.json"));
        DocumentView form = new DocumentView(Document.Open(dir + "/A.form"), options);
        DocumentView code = new DocumentView(Document.Open(dir + "/a.cs"), options);
        Console.WriteLine("form " + HasDesigner(form));
        Console.WriteLine("code " + HasDesigner(code));
    }
}
