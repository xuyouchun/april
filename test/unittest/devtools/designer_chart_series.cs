/* EXPECT
hidden True
shown True True True True
selected b
title True
added 3 3 ChartSeries
moved 1
deleted 2
drawn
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

// The series of a chart are edited on a bar over its bottom edge.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-chart-series", "null");
        ToolboxCatalog.RegisterDefaults();

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 500 x 400\n    Chart c (x: 10, y: 10, width: 400, height: 300)\n    {\n        ChartSeries a (title: \"One\", values: [1 2 3])\n        ChartSeries b (title: \"Two\", values: [3 2 1])\n    }\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        FormNode node = view.File!.Forms[0].Children[0];
        ChartSeriesEditor editor = view.SeriesBar;
        Console.WriteLine("hidden " + (editor.SlotBounds == null));

        view.Select(node);
        view.Loaded!.Root.LayoutChildren();
        Rectangle? firstAt = editor.BoundsOf(node.Children[0]);
        Rectangle? secondAt = editor.BoundsOf(node.Children[1]);
        Rectangle? slotAt = editor.SlotBounds;
        Rectangle first = firstAt.Value;
        Rectangle second = secondAt.Value;
        Rectangle plus = slotAt.Value;
        Console.WriteLine("shown " + (firstAt != null) + " " + (secondAt != null) + " " + (second.X > first.Right) + " " + (plus.X > second.Right));

        // a click selects the series
        editor.OnMouseDown(new MouseEvent(second.X + 3, second.Y + 3, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("selected " + view.Selected!.Name);

        // the title is typed
        editor.OnKeyDown(new KeyEvent(Key.F2, Modifiers.None, false));
        editor.TypedText = "Second";
        editor.Commit();
        Console.WriteLine("title " + (document.Text.IndexOf("title: \"Second\"") > 0));

        // the plus adds a series
        node = view.File!.Forms[0].Children[0];
        view.Select(node);
        view.Loaded!.Root.LayoutChildren();
        Rectangle? slotNow = editor.SlotBounds;
        Rectangle slot = slotNow.Value;
        editor.OnMouseDown(new MouseEvent(slot.X + 2, slot.Y + 2, MouseButton.Left, 1, Modifiers.None));
        node = view.File!.Forms[0].Children[0];
        Chart chart = (Chart)view.Loaded!.ControlOf(node)!;
        Console.WriteLine("added " + node.Children.Count + " " + chart.Series.Count + " " + view.Selected!.TypeName);

        // moved and deleted
        editor.OnKeyDown(new KeyEvent(Key.Left, Modifiers.Control, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("moved " + node.Children.IndexOf(view.Selected!));
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("deleted " + node.Children.Count);

        // drawn
        view.Select(node);
        Bitmap bitmap = new Bitmap(900, 700);
        editor.OnPaint(new Graphics(bitmap));
        Console.WriteLine("drawn");
    }
}
