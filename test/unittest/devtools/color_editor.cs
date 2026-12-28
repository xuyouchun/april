/* EXPECT
parse True #336699 True #80336699
parse2 True True False True
hsl #ff0000 #00ff00 #808080
pages 3 Custom Web System
pick #1e90ff 1
hex #123456 2
bad #123456 2
system True True
designer #336699 True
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

// The editor of the colors: the texts of the colors, the three pages of the drop-down area, and a color chosen in the property editor of the designer.
class Program
{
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
        Application.Initialize("color-editor", "null");

        Color c;
        Console.WriteLine("parse " + ColorText.TryParse("#369", out c) + " " + ColorText.Format(c) + " " + ColorText.TryParse("#80336699", out c) + " " + ColorText.Format(c));
        Console.WriteLine("parse2 " + ColorText.TryParse("Color.Red", out c) + " " + (c == Color.Red) + " " + ColorText.TryParse("#12", out c) + " " + ColorText.TryParse("dodgerblue", out c));
        Console.WriteLine("hsl " + ColorText.Format(ColorText.FromHsl(0, 100, 50)) + " " + ColorText.Format(ColorText.FromHsl(120, 100, 50)) + " " + ColorText.Format(ColorText.FromHsl(0, 0, 50)));

        PropertyCell cell = new PropertyCell();
        cell.Value = "#ff0000";
        String got = "";
        Int32 closed = 0;
        cell.Committed += (String s) => { got = s; };
        TabControl tabs = (TabControl)new ColorEditor().CreateDropDown(cell, () => { closed++; })!;
        Console.WriteLine("pages " + tabs.PageCount + " " + tabs.GetPage(0).Text + " " + tabs.GetPage(1).Text + " " + tabs.GetPage(2).Text);

        // the web page: a click on a swatch
        tabs.SelectedIndex = 1;
        tabs.LayoutChildren();
        TabPage web = tabs.GetPage(1);
        web.LayoutChildren();
        ColorGrid grid = (ColorGrid)web.Controls[0];
        Int32 at = -1;
        for (Int32 i = 0; i < grid.Colors.Count; i++)
            if (grid.Colors[i].Name == "DodgerBlue")
                at = i;

        Int32 size = grid.Width / grid.Columns;
        grid.OnMouseDown(new MouseEvent((at % grid.Columns) * size + 3, (at / grid.Columns) * size + 3, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("pick " + got + " " + closed);

        // the custom page: the text and Enter
        TabPage custom = tabs.GetPage(0);
        custom.LayoutChildren();
        TextBox box = (TextBox)custom.Controls[1];
        box.Text = "#123456";
        box.OnKeyDown(new KeyEvent(Key.Enter, Modifiers.None, false));
        Console.WriteLine("hex " + got + " " + closed);
        box.Text = "nonsense";
        box.OnKeyDown(new KeyEvent(Key.Enter, Modifiers.None, false));
        Console.WriteLine("bad " + got + " " + closed);

        // the system page has the colors of the theme
        TabPage system = tabs.GetPage(2);
        system.LayoutChildren();
        ColorGrid sys = (ColorGrid)system.Controls[0];
        Console.WriteLine("system " + (sys.Colors.Count > 10) + " " + (sys.Colors[0].Value == cell.Theme.Window));

        // in the designer
        PropertyGrid pg = new PropertyGrid();
        pg.SetBounds(0, 0, 320, 500);
        String text = "form F : Window\n{\n    size: 300 x 200\n    Label a (text: \"A\", x: 10, y: 10, width: 80, height: 20)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.Select(view.File!.Forms[0].Children[0]);
        pg.LayoutChildren();
        PropertyCell back = (PropertyCell)pg.RowValue(RowOf(pg, "BackColor"));
        back.Commit("#336699");
        PropertyCell back2 = (PropertyCell)pg.RowValue(RowOf(pg, "BackColor"));
        Console.WriteLine("designer " + back2.Value + " " + document.Text.Contains("backColor: #336699"));
    }
}
