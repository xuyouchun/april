/* EXPECT
default form.designer res.editor code
takes True True False
menu Open Form Designer|View Code|Add Code File
menu-res Open Resource Editor|View Code|Add Code File
menu-code 0
opened 1 [A.form [Design]] design True
code-tab 2 [A.form [Design]|A.form] True
same-document True
active-code True
close-one 1 True
design-again 2 True
close-all 0
pending 1 [A.form] code
res 1 [R.res [Resources]]
*/

import System;
import System.Forms;
import April.DevTools.Settings;
import April.Ide.Core;
import April.Ide.Editor;
import April.Ide.Designer;

using System;
using System.Collections;
using System.IO;
using System.Forms;
using April.DevTools.Settings;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Designer;

// A .form file opens in the designer by default, and as code on demand: two tabs of one document. A .res file likewise (the editor of resources).
class Program
{
    static String Titles(EditorTabs tabs, Document d)
    {
        List<EditorPage> pages = tabs.PagesOf(d);
        String s = "";
        for (Int32 i = 0; i < pages.Count; i++)
            s += (i > 0 ? "|" : "") + tabs.TitleOf(pages[i]);
        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-editors", "null");
        FormDesigner.Register();

        String dir = Path.GetFullPath("april_editors_test");
        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/A.form", "form A : Window\n{\n    title: \"x\"\n}\n");
        File.WriteAllText(dir + "/a.cs", "class A {}\n");
        File.WriteAllText(dir + "/R.res", "resources A\n{\n}\n");

        Console.WriteLine("default " + EditorKinds.DefaultFor(dir + "/A.form") + " " + EditorKinds.DefaultFor(dir + "/R.res") + " " + EditorKinds.DefaultFor(dir + "/a.cs"));
        Console.WriteLine("takes " + EditorKinds.Takes("form.designer", dir + "/A.form") + " " + EditorKinds.Takes("code", dir + "/A.form") + " " + EditorKinds.Takes("form.designer", dir + "/a.cs"));

        String names = "";
        List<FileMenuItem> items = FileMenu.ItemsFor(dir + "/A.form");
        for (Int32 i = 0; i < items.Count; i++)
            names += (i > 0 ? "|" : "") + items[i].Text;
        Console.WriteLine("menu " + names);
        names = "";
        items = FileMenu.ItemsFor(dir + "/R.res");
        for (Int32 i = 0; i < items.Count; i++)
            names += (i > 0 ? "|" : "") + items[i].Text;
        Console.WriteLine("menu-res " + names);
        Console.WriteLine("menu-code " + FileMenu.ItemsFor(dir + "/a.cs").Count);

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/settings.json"));
        DocumentManager manager = new DocumentManager();
        EditorTabs tabs = new EditorTabs(manager, options);

        // a double click: the designer
        Document form = manager.Open(dir + "/A.form");
        EditorPage? design = tabs.PageFor(form, "form.designer");
        Console.WriteLine("opened " + tabs.PagesOf(form).Count + " [" + Titles(tabs, form) + "] design " + (design != null && design.Content is FormDesignerView));

        // View Code: a second tab of the same document
        EditorPage? code = tabs.Show(form, "code");
        Console.WriteLine("code-tab " + tabs.PagesOf(form).Count + " [" + Titles(tabs, form) + "] " + (code != null && code.Code != null));
        Console.WriteLine("same-document " + (design!.Document == code!.Document));
        Console.WriteLine("active-code " + (tabs.ActiveView == code.Code));

        // the x of one tab: the tab goes, the document stays
        tabs.ClosePage(code);
        Console.WriteLine("close-one " + tabs.PagesOf(form).Count + " " + (manager.Count == 1));
        tabs.Show(form, "code");
        Console.WriteLine("design-again " + tabs.PagesOf(form).Count + " " + (tabs.ActiveView != null));
        manager.Close(form);
        Console.WriteLine("close-all " + tabs.PagesOf(form).Count);

        // a file that is asked as code is opened as code
        tabs.PendingKind = "code";
        Document asCode = manager.Open(dir + "/A.form");
        tabs.PendingKind = "";
        Console.WriteLine("pending " + tabs.PagesOf(asCode).Count + " [" + Titles(tabs, asCode) + "] " + tabs.PagesOf(asCode)[0].Kind);

        Document res = manager.Open(dir + "/R.res");
        Console.WriteLine("res " + tabs.PagesOf(res).Count + " [" + Titles(tabs, res) + "]");
    }
}
