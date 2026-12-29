/* EXPECT
loaded 0 Bar Sales 3 2
series 2025 3 9.5 True Line False
series-items (Name) kind markers ownKind title values xValues [6 8 9.5]
chart-items True True
pie Pie True
drawn True
sample 0 True True
toolbox True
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

// Chart in a form file: the series are nodes with their numbers, the categories are a list.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-chart", "null");
        ToolboxCatalog.RegisterDefaults();

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 500 x 400\n    Chart c (x: 10, y: 10, width: 400, height: 300, chartType: Bar, title: \"Sales\", categories: [\"Q1\" \"Q2\" \"Q3\"])\n    {\n        ChartSeries a (title: \"2025\", values: [4 7 5])\n        ChartSeries b (title: \"2026\", values: [6 8 9.5], ownKind: true, kind: Line, markers: false)\n    }\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        FormNode node = view.File!.Forms[0].Children[0];
        Chart chart = (Chart)view.Loaded!.ControlOf(node)!;
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + chart.ChartType + " " + chart.Title + " " + chart.Categories.Count + " " + chart.Series.Count);
        Console.WriteLine("series " + chart.Series[0].Title + " " + chart.Series[0].Values.Count + " " + chart.Series[1].Values[2] + " " + chart.Series[1].OwnKind + " " + chart.Series[1].Kind + " " + chart.Series[1].Markers);

        view.Select(node.Children[1]);
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        String values = "";
        for (Int32 i = 0; i < items.Count; i++)
        {
            keys += items[i].Key + " ";
            if (items[i].Key == "values")
                values = items[i].Value;
        }

        Console.WriteLine("series-items " + keys.Trim() + " " + values);

        view.Select(node);
        items = view.Properties.GetItems();
        keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + " ";

        Console.WriteLine("chart-items " + (keys.IndexOf("chartType") >= 0) + " " + (keys.IndexOf("showLegend") >= 0));

        // the type is changed in the property grid
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == "chartType")
                view.Properties.Set(items[i], "Pie");

        node = view.File!.Forms[0].Children[0];
        chart = (Chart)view.Loaded!.ControlOf(node)!;
        Console.WriteLine("pie " + chart.ChartType + " " + (document.Text.IndexOf("chartType: Pie") > 0));

        // it is drawn in the designer, and when it has no series it shows a sample
        Bitmap bitmap = new Bitmap(500, 400);
        chart.OnPaint(new Graphics(bitmap));
        Console.WriteLine("drawn " + (chart.PlotArea.Width > 0));

        Document empty = Document.CreateUntitled(2);
        empty.Buffer.Replace(0, 0, "form G : Window\n{\n    size: 500 x 400\n    Chart c (x: 10, y: 10, width: 400, height: 300)\n}\n");
        FormDesignerView view2 = new FormDesignerView(empty);
        view2.SetBounds(0, 0, 900, 700);
        view2.LayoutChildren();
        Chart sample = (Chart)view2.Loaded!.ControlOf(view2.File!.Forms[0].Children[0])!;
        sample.OnPaint(new Graphics(bitmap));
        Console.WriteLine("sample " + sample.Series.Count + " " + (sample.AxisMaximum > 0) + " " + sample.DesignMode);

        Boolean found = false;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (ToolboxCatalog.Entries[i].TypeName == "Chart")
                found = ToolboxCatalog.Entries[i].Category == ToolboxCatalog.CommonControls;

        Console.WriteLine("toolbox " + found);
    }
}
