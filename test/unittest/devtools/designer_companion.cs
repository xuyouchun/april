/* EXPECT
form cs,vb
res cs,vb
others 0 0 0
plain False True
cs-res using System;|using System.Drawing;|using System.Resources;||namespace App;||public partial class Form1|{|}
vb-form Imports System|Imports System.Forms||Partial Public Class Form1|End Class
vb-ns Imports System|Imports System.Drawing|Imports System.Resources||Namespace App||    Partial Public Class Form1|    End Class||End Namespace
cs-nested using System;|using System.Drawing;|using System.Resources;||public partial class Form1|{|    public static partial class Resources|    {|    }|}
vb-nested Imports System|Imports System.Drawing|Imports System.Resources||Partial Public Class Form1|    Partial Public NotInheritable Class Resources|    End Class|End Class
none True
menu Add Code File| C# (.cs)|Visual Basic (.vb)
made True True
class Form1 True True
after Visual Basic (.vb)
find .cs
remove-file <project>|<files>|<file><path>*.cs</path></file>|<file><path>keep.cs</path></file>|</files>|</project> True
nest A.form.res
fake cs,vb,fk True
template form-fk True
fake-menu 3
handler cs True True
handler vb True True
*/

import System;
import April.DevTools.Languages;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Languages;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Designer;

// A language that is not one of the IDE: it tells that it can write the code beside a resource file, and nothing else is needed for the IDE to offer it.
class FakeLanguage : LanguageSupport
{
    public FakeLanguage() : base("fakelang")
    {
        Extensions = new String[] { ".fk" };
    }

    public override Boolean SupportsCompanion(String kind) => kind == "res" || kind == "form";

    public override CompanionCode? CreateCompanion(CompanionRequest request) => new CompanionCode("fake " + request.ClassName);

    public override String ProjectTitle => "Fake";
}

class Program
{
    static String Flat(String text) => text.Replace("\r", "").TrimEnd('\n').Replace("\n", "|");

    static String Exts(List<LanguageSupport> list)
    {
        String s = "";
        for (Int32 i = 0; i < list.Count; i++)
            s += (i > 0 ? "," : "") + list[i].CompanionExtension.TrimStart('.');

        return s;
    }

    static String Titles(List<FileMenuItem> items)
    {
        String s = "";
        for (Int32 i = 0; i < items.Count; i++)
            s += (i > 0 ? "|" : "") + items[i].Text;

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        FormDesigner.Register();
        Console.WriteLine("form " + Exts(Languages.CompanionLanguages("form")));
        Console.WriteLine("res " + Exts(Languages.CompanionLanguages("res")));
        Console.WriteLine("others " + Languages.CompanionLanguages("json").Count + " " + Languages.CompanionLanguages("text").Count + " " + Languages.CompanionLanguages("").Count);
        LanguageSupport json = Languages.ForName("json")!;
        Console.WriteLine("plain " + json.SupportsCompanion("res") + " " + (json.CreateCompanion(new CompanionRequest("/p/A.form", "form", "A", "")) == null));

        LanguageSupport cs = Languages.ForName("csharp")!;
        LanguageSupport vb = Languages.ForName("visualbasic")!;
        Console.WriteLine("cs-res " + Flat(cs.CreateCompanion(new CompanionRequest("/p/Form1.form.res", "res", "Form1", "App"))!.Text));
        Console.WriteLine("vb-form " + Flat(vb.CreateCompanion(new CompanionRequest("/p/Form1.form", "form", "Form1", ""))!.Text));
        Console.WriteLine("vb-ns " + Flat(vb.CreateCompanion(new CompanionRequest("/p/Form1.form.res", "res", "Form1", "App"))!.Text));

        CompanionRequest nested = new ResSupport().DescribeCompanion("/p/Form1.form.res")!;
        Console.WriteLine("cs-nested " + Flat(cs.CreateCompanion(nested)!.Text));
        Console.WriteLine("vb-nested " + Flat(vb.CreateCompanion(nested)!.Text));

        String dir = Path.GetFullPath("april_companion_test");
        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/Form1.form.res", "namespace App;\nresources Form1\n{\n}\n");
        Console.WriteLine("none " + (Languages.FindCompanion(dir + "/Form1.form.res", "res") == ""));

        List<FileMenuItem> items = FileMenu.ItemsFor(dir + "/Form1.form.res");
        FileMenuItem add = items[items.Count - 1];
        Console.WriteLine("menu " + add.Text + "| " + Titles(add.Children));
        add.Children[0].Run(dir + "/Form1.form.res");
        String made = File.ReadAllText(dir + "/Form1.form.res.cs");
        Console.WriteLine("made " + File.Exists(dir + "/Form1.form.res.cs") + " " + made.Contains("namespace App;"));
        Console.WriteLine("class Form1 " + made.Contains("public partial class Form1") + " " + made.Contains("public static partial class Resources"));
        items = FileMenu.ItemsFor(dir + "/Form1.form.res");
        Console.WriteLine("after " + Titles(items[items.Count - 1].Children));
        Console.WriteLine("find " + Languages.FindCompanion(dir + "/Form1.form.res", "res").Substring(dir.Length + "/Form1.form.res".Length));

        String proj = "<project>\n<files>\n<file><path>*.cs</path></file>\n<file><path>a/gone.cs</path></file>\n<file><path>keep.cs</path></file>\n<file><path>a/x/y.cs</path></file>\n</files>\n</project>";
        String removed = ProjectEditor.RemoveFile(ProjectEditor.RemoveFile(proj, "a/gone.cs")!, "a/x")!;
        Console.WriteLine("remove-file " + Flat(removed.Replace("\n", "\n")) + " " + (ProjectEditor.RemoveFile("<project></project>", "a.cs") == "<project></project>"));

        List<String> names = new List<String>();
        names.Add("A.form");
        names.Add("A.form.res");
        names.Add("A.form.res.cs");
        Console.WriteLine("nest " + SolutionTree.ParentName("A.form.res.cs", names));

        // a language that the IDE does not have: it is offered after Register, with no change in the IDE
        Languages.Register(new FakeLanguage());
        Console.WriteLine("fake " + Exts(Languages.CompanionLanguages("res")) + " " + (Languages.CompanionLanguages("form").Count == 3));
        FormSupport form = new FormSupport();
        List<ItemTemplate> templates = form.GetItemTemplates(new ItemContext("P", "/p", "/p"));
        Boolean has = false;
        for (Int32 i = 0; i < templates.Count; i++)
            if (templates[i].Id == "form-fk")
                has = true;

        Console.WriteLine("template form-fk " + has);
        File.WriteAllText(dir + "/Other.form", "form Other : Window\n{\n}\n");
        items = FileMenu.ItemsFor(dir + "/Other.form");
        Console.WriteLine("fake-menu " + items[items.Count - 1].Children.Count);

        String code = "public partial class A\n{\n}\n";
        Console.WriteLine("handler cs " + cs.AddEventHandler(code, "ok_Click").Contains("void ok_Click()") + " " + (cs.AddEventHandler(cs.AddEventHandler(code, "ok_Click"), "ok_Click") == cs.AddEventHandler(code, "ok_Click")));
        String vcode = "Partial Public Class A\nEnd Class\n";
        Console.WriteLine("handler vb " + vb.AddEventHandler(vcode, "ok_Click").Contains("Sub ok_Click()") + " " + (vb.AddEventHandler(vb.AddEventHandler(vcode, "ok_Click"), "ok_Click") == vb.AddEventHandler(vcode, "ok_Click")));

        Directory.Delete(dir, true);
    }
}
