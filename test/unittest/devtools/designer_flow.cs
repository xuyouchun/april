/* EXPECT
wrap 0,0 44,0 0,24
line 0,0 44,0 88,0
column 0,0 0,24 44,0
loaded 0 2 0,0 52,0 0,26
dropped Label True True False
toolbox True True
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

// FlowPanel: the children go along a row and wrap, or along a column; the loader reads its properties, a control that is dropped in it has a size and no place.
class Program
{
    static String Places(FlowPanel panel)
    {
        String text = "";
        for (Int32 i = 0; i < panel.Controls.Count; i++)
            text += (i > 0 ? " " : "") + panel.Controls[i].X + "," + panel.Controls[i].Y;

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-flow", "null");
        ToolboxCatalog.RegisterDefaults();

        FlowPanel panel = new FlowPanel();
        panel.Spacing = 4;
        panel.SetBounds(0, 0, 100, 100);
        for (Int32 i = 0; i < 3; i++)
        {
            Button b = new Button();
            b.SetBounds(0, 0, 40, 20);
            panel.Controls.Add(b);
        }

        panel.LayoutChildren();
        Console.WriteLine("wrap " + Places(panel));
        panel.WrapContents = false;
        panel.LayoutChildren();
        Console.WriteLine("line " + Places(panel));
        panel.WrapContents = true;
        panel.Orientation = Orientation.Vertical;
        panel.SetBounds(0, 0, 100, 50);
        panel.LayoutChildren();
        Console.WriteLine("column " + Places(panel));

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 400 x 300\n    FlowPanel flow (x: 10, y: 10, width: 120, height: 100, spacing: 2, orientation: Horizontal)\n    {\n        Button a (text: \"A\", width: 50, height: 24)\n        Button b (text: \"B\", width: 50, height: 24)\n        Button c (text: \"C\", width: 50, height: 24)\n    }\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        FlowPanel flow = (FlowPanel)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0])!;
        flow.LayoutChildren();
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + flow.Spacing + " " + Places(flow));

        // a control put in the panel has a size and no place
        view.Select(view.File!.Forms[0].Children[0]);
        view.AddToSelection("Label");
        FormNode added = view.File!.Forms[0].Children[0].Children[3];
        Console.WriteLine("dropped " + added.TypeName + " " + (added.Property("x") == null) + " " + (added.Property("width") != null) + " " + view.CanMove(added));

        Boolean found = false;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (ToolboxCatalog.Entries[i].TypeName == "FlowPanel")
                found = ToolboxCatalog.Entries[i].Category == ToolboxCatalog.Containers;

        Console.WriteLine("toolbox " + found + " " + FormDesignerView.IsContainer("FlowPanel"));
    }
}
