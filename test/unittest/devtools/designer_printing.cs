/* EXPECT
loaded 0 Report 150 True 4
dialog Print it
control 2 300
items (Name) documentName landscape resolution onBeginPrint onEndPrint onPrintPage
toolbox PrintPreviewControl:Common Controls PrintDialog:Dialogs PageSetupDialog:Dialogs PrintPreviewDialog:Dialogs PrintDocument:Components
events BeginPrint,PrintPage,EndPrint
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
using April.Ide.Core;
using April.Ide.Designer;
using April.DevTools.Controls;

// Printing in a form file: the document and the dialogs are components, the preview is a control.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-printing", "null");
        ToolboxCatalog.RegisterDefaults();

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 500 x 400\n    PrintDocument doc (documentName: \"Report\", resolution: 150, landscape: true, onPrintPage: Page)\n    PrintDialog pd (title: \"Print it\")\n    PageSetupDialog ps (title: \"Setup\")\n    PrintPreviewDialog pp (title: \"Preview\")\n    PrintPreviewControl pc (x: 10, y: 10, width: 300, height: 200, columns: 2)\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        LoadedForm loaded = view.Loaded!;
        PrintDocument doc = (PrintDocument)loaded.Components[0];
        Console.WriteLine("loaded " + loaded.Problems.Count + " " + doc.DocumentName + " " + doc.Resolution + " " + doc.Landscape + " " + loaded.Components.Count);
        Console.WriteLine("dialog " + ((PrintDialog)loaded.Components[1]).Title);

        PrintPreviewControl pc = (PrintPreviewControl)loaded.ControlOf(view.File!.Forms[0].Children[4])!;
        Console.WriteLine("control " + pc.Columns + " " + pc.Width);

        view.Select(view.File!.Forms[0].Children[0]);
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + " ";

        Console.WriteLine("items " + keys.Trim());

        String found = "";
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
        {
            String name = ToolboxCatalog.Entries[i].TypeName;
            if (name == "PrintDocument" || name == "PrintDialog" || name == "PageSetupDialog" || name == "PrintPreviewDialog" || name == "PrintPreviewControl")
                found += name + ":" + ToolboxCatalog.Entries[i].Category + " ";
        }

        Console.WriteLine("toolbox " + found.Trim());
        List<String> events = FormEvents.For("PrintDocument", false);
        String list = "";
        for (Int32 i = 0; i < events.Count; i++)
            list += (i > 0 ? "," : "") + events[i];

        Console.WriteLine("events " + list);
    }
}
