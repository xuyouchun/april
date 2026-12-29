/* EXPECT
hint False
rows 56 Pointer|Common Controls|Button
designer True
icons True
armed Button
pointer []
escape Button [] 
double 2 Label
filter 2 Common Controls|TreeView
close 33
closed-kept 1 Common Controls 33
menus MenuBar|ContextMenu|ToolStrip|ToolStripContainer|StatusBar True
dialogs OpenFileDialog|SaveFileDialog|FolderBrowserDialog|ColorDialog|FontDialog|PrintDialog|PageSetupDialog|PrintPreviewDialog True
frame True 25 53
control-frame False
form-size True 2 400 x 300 -> 416 x 304
new-controls 8 0
snap 16 24 8
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Controls;
using April.Ide.Core;
using April.Ide.Designer;

// The toolbox is a window of the IDE that follows the active designer; the designer draws the frame of a window and sets its size with the mouse.
class Program
{
    static FormDesignerView Make(String text)
    {
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        return view;
    }

    static Boolean Drawn(Bitmap b)
    {
        for (Int32 y = 0; y < b.Height; y++)
            for (Int32 x = 0; x < b.Width; x++)
                if ((b.GetRaw(x, y) >> 24) != 0)
                    return true;

        return false;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-toolbox", "null");
        ToolboxCatalog.RegisterDefaults();
        ToolboxState.Path = "toolbox-test.json";

        ToolboxView toolbox = new ToolboxView();
        toolbox.SetBounds(0, 0, 220, 500);
        toolbox.LayoutChildren();
        Console.WriteLine("hint " + toolbox.Showing);

        FormDesignerView view = Make("form F : Window\n{\n    title: \"T\"\n    size: 400 x 300\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n}\n");
        EditorHost.SetActive(view);
        toolbox.Refill();
        Console.WriteLine("rows " + toolbox.RowCount + " " + toolbox.RowText(0) + "|" + toolbox.RowText(1) + "|" + toolbox.RowText(2));
        Console.WriteLine("designer " + (toolbox.Designer == view && toolbox.Showing));

        // every control has an icon of its own
        Boolean icons = true;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (!Drawn(ToolboxCatalog.Entries[i].Sample.GetIcon(16, Color.Black)))
                icons = false;

        Console.WriteLine("icons " + icons);

        toolbox.Clicked(2, 1);
        Console.WriteLine("armed " + view.Armed);
        toolbox.Clicked(0, 1);
        Console.WriteLine("pointer [" + view.Armed + "]");

        // Escape takes the tool away
        toolbox.Clicked(2, 1);
        String before = view.Armed;
        toolbox.OnKeyDown(new KeyEvent(Key.Escape, Modifiers.None, false));
        Console.WriteLine("escape " + before + " [" + view.Armed + "] ");

        // a double click puts the control in the form
        toolbox.Clicked(8, 2);
        Console.WriteLine("double " + view.File!.Forms[0].Children.Count + " " + view.Selected!.TypeName);

        toolbox.Filter = "tree";
        Console.WriteLine("filter " + toolbox.RowCount + " " + toolbox.RowText(0) + "|" + toolbox.RowText(1));
        toolbox.Filter = "";
        toolbox.Clicked(1, 1);
        Console.WriteLine("close " + toolbox.RowCount);

        // the closed categories are kept for the next run
        ToolboxView again = new ToolboxView();
        again.SetBounds(0, 0, 220, 500);
        again.LayoutChildren();
        Console.WriteLine("closed-kept " + again.Closed.Count + " " + again.Closed[0] + " " + again.RowCount);

        String menus = "", dialogs = "";
        Boolean mc = true, dc = true;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
        {
            ToolboxEntry e = ToolboxCatalog.Entries[i];
            if (e.Category == ToolboxCatalog.MenusAndToolbars) { menus += (menus.Length > 0 ? "|" : "") + e.TypeName; }
            if (e.Category == ToolboxCatalog.Dialogs) { dialogs += (dialogs.Length > 0 ? "|" : "") + e.TypeName; dc = dc && e.IsComponent; }
            if (e.TypeName == "MenuBar" || e.TypeName == "ContextMenu") mc = mc && e.IsComponent;
        }
        Console.WriteLine("menus " + menus + " " + mc);
        Console.WriteLine("dialogs " + dialogs + " " + dc);

        // the frame of a window
        Console.WriteLine("frame " + view.HasFrame + " " + view.ClientOrigin.X + " " + view.ClientOrigin.Y);
        FormDesignerView control = Make("form C : Panel\n{\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n}\n");
        Console.WriteLine("control-frame " + control.HasFrame);

        // the handle of the corner sets the size, on the grid of 8
        view.Select(view.File!.Forms[0]);
        DesignGlass glass = null!;
        for (Int32 i = 0; i < view.Controls.Count; i++)
            for (Int32 k = 0; k < view.Controls[i].Controls.Count; k++)
                if (view.Controls[i].Controls[k] is DesignGlass)
                    glass = (DesignGlass)view.Controls[i].Controls[k];

        Int32 ox = view.ClientOrigin.X, oy = view.ClientOrigin.Y;
        glass.OnMouseDown(new MouseEvent(ox + 400, oy + 300, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseMove(new MouseEvent(ox + 413, oy + 303, MouseButton.Left, 1, Modifiers.None));
        glass.OnMouseUp(new MouseEvent(ox + 413, oy + 303, MouseButton.Left, 1, Modifiers.None));
        String t = view.File!.Forms[0].Property("size")!.Value.Source;
        Console.WriteLine("form-size " + (t == "416 x 304") + " " + view.File.Forms[0].Children.Count + " 400 x 300 -> " + t);
        FormDesignerView more = Make("form N : Window\n{\n    size: 400 x 300\n    ProgressBar p (x: 1, y: 1, width: 100, height: 18, value: 30)\n    TrackBar t (x: 1, y: 30, width: 100, height: 28)\n    NumericUpDown n (x: 1, y: 60, width: 90, height: 26)\n    GroupBox g (text: \"G\", x: 1, y: 90, width: 120, height: 80)\n    LinkLabel l (text: \"link\", x: 1, y: 180, width: 60, height: 20)\n    ListView v (x: 150, y: 1, width: 200, height: 100)\n    DateTimePicker d (x: 150, y: 110, width: 130, height: 26)\n    MonthCalendar m (x: 150, y: 140, width: 224, height: 150)\n}\n");
        Console.WriteLine("new-controls " + (more.Loaded!.Controls.Count - 1) + " " + more.Loaded.Problems.Count);
        Console.WriteLine("snap " + DesignGlass.Snap(13, 8) + " " + DesignGlass.Snap(21, 8) + " " + DesignGlass.SnapRect(new Rectangle(3, 5, 20, 20), -1, 8).Y);
    }
}
