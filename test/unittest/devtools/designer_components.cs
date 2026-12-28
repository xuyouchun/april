/* EXPECT
loaded 2 2 0 openDlg Open 250
timer (Name) interval enabled onTick!
name ticker Design 250
dialog "Open" "All|*.*" True
added 6 button1 button2 Timer timer1 True
components 3
tray 3
rename-bad False False False False
rename True accept
undo ok
more 3 Cut - True 300 DoWork!
dialogs #00ff80 Mono 18 True
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;
import April.DevTools.Controls;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.Ide.Core;
using April.Ide.Designer;
using April.DevTools.Controls;

// The components of a form (a dialog, a timer): they are made by the loader, shown in the tray, selected, listed with their properties, added with a name; every node has a Name that
// can be changed.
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
        Application.Initialize("designer-components", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    OpenFileDialog openDlg (title: \"Open\", filter: \"All|*.*\")\n    Timer ticker (interval: 250, onTick: Ticked)\n    Button ok (text: \"OK\", x: 10, y: 10, width: 80, height: 26)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        LoadedForm loaded = view.Loaded!;
        Console.WriteLine("loaded " + loaded.Components.Count + " " + loaded.Controls.Count + " " + loaded.Problems.Count + " " + loaded.Components[0].Name + " " + ((OpenFileDialog)loaded.Components[0]).Title + " " + ((Timer)loaded.Components[1]).Interval);

        view.Select(view.File!.Forms[0].Children[1]);
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + (items[i].IsEvent ? "!" : "") + " ";

        Console.WriteLine("timer " + keys.Trim());
        Console.WriteLine("name " + Find(items, "(Name)")!.Value + " " + Find(items, "(Name)")!.Group + " " + Find(items, "interval")!.Value);

        view.Select(view.File!.Forms[0].Children[0]);
        items = view.Properties.GetItems();
        Console.WriteLine("dialog " + Find(items, "title")!.Value + " " + Find(items, "filter")!.Value + " " + (Find(items, "x") == null));

        // the new nodes have names
        view.Select(view.File!.Forms[0]);
        view.AddToSelection("Button");
        view.AddToSelection("Button");
        view.AddToSelection("Timer");
        FormNode form = view.File!.Forms[0];
        Console.WriteLine("added " + form.Children.Count + " " + form.Children[3].Name + " " + form.Children[4].Name + " " + form.Children[5].TypeName + " " + form.Children[5].Name + " " + form.Children[5].Parent!.IsForm);
        Console.WriteLine("components " + view.Loaded!.Components.Count);

        // the tray
        view.LayoutChildren();
        Console.WriteLine("tray " + view.Loaded!.ComponentNodes.Count);
        view.Select(form.Children[2]);
        view.Select(form.Children[0]);

        // the name
        FormNode ok = form.Children[2];
        view.Select(ok);
        items = view.Properties.GetItems();
        PropertyItem nameItem = Find(items, "(Name)")!;
        Console.WriteLine("rename-bad " + view.Properties.Set(nameItem, "ticker") + " " + view.Properties.Set(nameItem, "1abc") + " " + view.Properties.Set(nameItem, "a b") + " " + view.Properties.Set(nameItem, "openDlg"));
        Console.WriteLine("rename " + view.Properties.Set(nameItem, "accept") + " " + view.File!.Forms[0].Children[2].Name);
        document.Buffer.Undo();
        Console.WriteLine("undo " + view.File!.Forms[0].Children[2].Name);

        // the menu, the tool tips and the worker: made by the loader, with their own properties and events
        String more = "form G : Window\n{\n    ContextMenu ctx (items: [\"Cut\" \"-\" \"Paste\"], onOpening: Opening)\n    ToolTip tips (delay: 300)\n    BackgroundWorker work (onDoWork: Work)\n}\n";
        Document d2 = Document.CreateUntitled(2);
        d2.Buffer.Replace(0, 0, more);
        FormDesignerView v2 = new FormDesignerView(d2);
        v2.SetBounds(0, 0, 900, 700);
        v2.LayoutChildren();
        LoadedForm l2 = v2.Loaded!;
        ContextMenu cm = (ContextMenu)l2.Components[0];
        List<KnownProperty> menuProps = FormKnown.ForComponent(cm);
        v2.Select(v2.File!.Forms[0].Children[2]);
        List<String> events = FormEvents.For("BackgroundWorker", false);
        Console.WriteLine("more " + l2.Components.Count + " " + cm.Items[0].Text + " " + (cm.Items[1].IsSeparator ? "-" : "?") + " " + (menuProps[0].Value.IndexOf("Paste") > 0) + " " + ((ToolTip)l2.Components[1]).Delay + " " + events[0] + "!");

        String dlg = "form H : Window\n{\n    ColorDialog cd (color: #00FF80)\n    FontDialog fd (family: \"Mono\", size: 18, bold: true)\n}\n";
        Document d3 = Document.CreateUntitled(3);
        d3.Buffer.Replace(0, 0, dlg);
        FormDesignerView v3 = new FormDesignerView(d3);
        v3.SetBounds(0, 0, 900, 700);
        v3.LayoutChildren();
        LoadedForm l3 = v3.Loaded!;
        FontDialog fdlg = (FontDialog)l3.Components[1];
        Console.WriteLine("dialogs " + FormKnown.Hex(((ColorDialog)l3.Components[0]).Color) + " " + fdlg.Family + " " + fdlg.Size + " " + fdlg.Bold);
    }
}
