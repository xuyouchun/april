/* EXPECT
values #112233 | 2024-05-17 08:30:00 | 30 x 40 | 5, 6 | Left | Top
editors True True True 4
set True #336699 True 2025 True Top, Right
bad False False
parts 2 Extent.Width=30
part-set True 30x50 True 9,6
expand 2 True
collapse 0
calendar 2024-5 0
day 2024-05-17 08:30:00 1
next 6
font Segoe UI, 12, bold, italic 2
font-parse True Arial9FalseFalse False
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;

using System;
using System.Collections;
using System.Reflection;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Controls;

[Flags]
enum Sides { None = 0, Left = 1, Top = 2, Right = 4 }

class Thing
{
    public Color Tint { get; set; } = Color.FromArgb(255, 17, 34, 51);
    public DateTime When { get; set; } = new DateTime(2024, 5, 17, 8, 30, 0);
    public Size Extent { get; set; } = new Size(30, 40);
    public Point Spot { get; set; } = new Point(5, 6);
    public Sides Edges { get; set; } = Sides.Left | Sides.Top;
}

// The property editor of the objects uses the editors of the types: the colors, the dates, the sizes with their parts, the flags.
class Program
{
    static PropertyItem Find(List<PropertyItem> items, String key)
    {
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == key)
                return items[i];

        return null!;
    }

    static Int32 RowOf(PropertyGrid grid, String key)
    {
        for (Int32 i = 0; i < grid.RowCount; i++)
            if (((Label)grid.RowKey(i)).Text == key)
                return i;

        return -1;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("object-editors", "null");

        PropertyGrid grid = new PropertyGrid();
        grid.SetBounds(0, 0, 320, 500);
        Thing thing = new Thing();
        ObjectPropertySource source = PropertyHub.ShowObject(thing, "Thing");
        List<PropertyItem> items = source.GetItems();
        Console.WriteLine("values " + Find(items, "Tint").Value + " | " + Find(items, "When").Value + " | " + Find(items, "Extent").Value + " | " + Find(items, "Spot").Value + " | " + Find(items, "Edges").Value);
        Console.WriteLine("editors " + (Find(items, "Tint").Editor is ColorEditor) + " " + (Find(items, "When").Editor is DateTimeEditor) + " " + (Find(items, "Edges").Editor is FlagsEditor) + " " + Find(items, "Edges").Choices.Count);
        Console.WriteLine("set " + source.Set(Find(items, "Tint"), "#336699") + " " + ColorText.Format(thing.Tint) + " " + source.Set(Find(items, "When"), "2025-01-02 03:04:05") + " " + thing.When.Year + " " + source.Set(Find(items, "Edges"), "Top | Right") + " " + thing.Edges);
        Console.WriteLine("bad " + source.Set(Find(items, "Tint"), "zzz") + " " + source.Set(Find(items, "Extent"), "1") );

        items = source.GetItems();
        PropertyItem extent = Find(items, "Extent");
        Console.WriteLine("parts " + extent.Children.Count + " " + extent.Children[0].Key + "=" + extent.Children[0].Value);
        Console.WriteLine("part-set " + source.Set(extent.Children[1], "50") + " " + thing.Extent.Width + "x" + thing.Extent.Height + " " + source.Set(Find(items, "Spot").Children[0], "9") + " " + thing.Spot.X + "," + thing.Spot.Y);

        // the rows: the parts are shown when the item is opened
        grid.SetMode(false, false);
        Int32 before = grid.RowCount;
        grid.ToggleExpanded("Extent");
        Console.WriteLine("expand " + (grid.RowCount - before) + " " + (RowOf(grid, "Width") >= 0));
        grid.ToggleExpanded("Extent");
        Console.WriteLine("collapse " + (grid.RowCount - before));

        // the editors
        PropertyCell cell = new PropertyCell();
        cell.SetBounds(0, 0, 200, 20);
        cell.Value = "2024-05-17 08:30:00";
        String got = "";
        Int32 closed = 0;
        cell.Committed += (String s) => { got = s; };
        Panel area = (Panel)new DateTimeEditor().CreateDropDown(cell, () => { closed++; })!;
        CalendarGrid cal = (CalendarGrid)area.Controls[3];
        Console.WriteLine("calendar " + cal.Year + "-" + cal.Month + " " + cal.DayAt(0, 0));
        Int32 w = cal.Width / 7, h = cal.Height / 7;
        Int32 col = (Int32)new DateTime(2024, 5, 1).DayOfWeek;
        cal.OnMouseDown(new MouseEvent(((col + 16) % 7) * w + 2, ((col + 16) / 7 + 1) * h + 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("day " + got + " " + closed);
        ((Button)area.Controls[2]).OnClick();
        Console.WriteLine("next " + cal.Month);

        PropertyCell fcell = new PropertyCell();
        fcell.Value = "Segoe UI, 12, bold";
        fcell.Committed += (String s) => { got = s; };
        Panel fpanel = (Panel)new FontEditor().CreateDropDown(fcell, () => { closed++; })!;
        ((CheckBox)fpanel.Controls[5]).Checked = true;
        ((Button)fpanel.Controls[6]).OnClick();
        Console.WriteLine("font " + got + " " + closed);
        string family;
        int size;
        bool bold, italic;
        Console.WriteLine("font-parse " + FontText.TryParse("Arial, 9", out family, out size, out bold, out italic) + " " + family + size + bold + italic + " " + FontText.TryParse("Arial", out family, out size, out bold, out italic));
    }
}
