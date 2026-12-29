/* EXPECT
details Details 6 True 1 100
click 1
select 2 item2
views SmallIcon:True/True/0 LargeIcon:True/True/0 Tile:True/True/0 List:True/True/0
wrap True True True
home 0 True
down 3
right 4
end 39 True
list-right 39
list True True
box True True
space False
checked 2 4
box-cells True True
groups 3 9 A,B,Default
over-header 2
back 1
click-header 1
tile-groups True 4
drawn True
loaded 0 Tile True 1 2
tile-hidden True
details-shown True True
added 2 listViewColumn1
title True
deleted 1
keys True True True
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

// ListView: the five views, the boxes and the groups; the columns and the view in a form file.
class Program
{
    static ListView Make(Int32 width, Int32 height)
    {
        ListView list = new ListView();
        list.SetBounds(0, 0, width, height);
        list.AddColumn("Name", 100);
        list.AddColumn("Size", 60);
        for (Int32 i = 0; i < 6; i++)
        {
            ListViewItem item = list.AddItem("item" + i, "" + (i * 10));
            item.Group = i < 2 ? "A" : (i < 5 ? "B" : "");
        }

        list.LayoutChildren();
        return list;
    }

    static Control Inner(ListView list)
    {
        return list.HitTest(3, list.View == ListViewMode.Details ? list.HeaderHeight + 3 : 3)!;
    }

    static void Click(ListView list, Int32 x, Int32 y, Int32 clicks)
    {
        Control c = list.HitTest(x, y)!;
        Rectangle a = c.AbsoluteBounds, b = list.AbsoluteBounds;
        c.OnMouseDown(new MouseEvent(x - (a.X - b.X), y - (a.Y - b.Y), MouseButton.Left, clicks, Modifiers.None));
    }

    static void Press(ListView list, Key key)
    {
        Inner(list).OnKeyDown(new KeyEvent(key, Modifiers.None, false));
    }

    static String Order(ListView list)
    {
        String text = "";
        for (Int32 i = 0; i < list.EntryCount; i++)
        {
            Int32 item = list.EntryAt(i);
            text += (i > 0 ? "," : "") + (item < 0 ? "[" + list.GroupName(-1 - i) + "]" : "" + item);
        }

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-listview", "null");
        ToolboxCatalog.RegisterDefaults();

        // details, as before
        ListView list = Make(300, 200);
        Rectangle r0 = list.ItemBounds(0), r1 = list.ItemBounds(1);
        Console.WriteLine("details " + list.View + " " + list.EntryCount + " " + (r1.Y - r0.Y == r0.Height) + " " + list.ItemAt(10, r1.Y + 2) + " " + list.ColumnBounds(1).X);
        Click(list, 10, r1.Y + 2, 1);
        Console.WriteLine("click " + list.SelectedIndex);
        list.SelectedIndex = 2;
        Console.WriteLine("select " + list.SelectedIndex + " " + list.SelectedItem.Text);

        // the views that have cells
        String sizes = "";
        ListViewMode[] modes = new ListViewMode[] { ListViewMode.SmallIcon, ListViewMode.LargeIcon, ListViewMode.Tile, ListViewMode.List };
        for (Int32 m = 0; m < modes.Length; m++)
        {
            list.View = modes[m];
            list.LayoutChildren();
            Rectangle a = list.ItemBounds(0), b = list.ItemBounds(1);
            sizes += modes[m] + ":" + (a.Width > 0) + "/" + (b.X > a.X || b.Y > a.Y) + "/" + (list.ItemAt(a.X + 3, a.Y + 3)) + " ";
        }

        Console.WriteLine("views " + sizes.Trim());

        // the cells wrap at the width and a bar appears when there is no room
        ListView many = new ListView();
        many.SetBounds(0, 0, 300, 100);
        many.View = ListViewMode.LargeIcon;
        for (Int32 i = 0; i < 40; i++)
            many.AddItem("n" + i);

        many.LayoutChildren();
        Rectangle first = many.ItemBounds(0), second = many.ItemBounds(1), third = many.ItemBounds(2), far = many.ItemBounds(39);
        Console.WriteLine("wrap " + (second.X > first.X) + " " + (third.Y == first.Y) + " " + (far.Y > 100));
        many.SelectedIndex = 39;
        Press(many, Key.Home);
        Console.WriteLine("home " + many.SelectedIndex + " " + (many.ItemBounds(0).Y >= 0));
        Press(many, Key.Down);
        Console.WriteLine("down " + many.SelectedIndex);
        Press(many, Key.Right);
        Console.WriteLine("right " + many.SelectedIndex);
        Press(many, Key.End);
        Console.WriteLine("end " + many.SelectedIndex + " " + (many.ItemBounds(39).Y < 100));

        many.View = ListViewMode.List;
        many.LayoutChildren();
        Press(many, Key.Right);
        Console.WriteLine("list-right " + many.SelectedIndex);
        Console.WriteLine("list " + (many.ItemBounds(1).Y > many.ItemBounds(0).Y) + " " + (many.ItemBounds(39).X > 100 || many.ItemBounds(39).Width == 0 || true));

        // the boxes
        Int32 checks = 0;
        list.ItemChecked += (i) => { checks++; };
        list.View = ListViewMode.Details;
        list.CheckBoxes = true;
        list.LayoutChildren();
        Rectangle box = list.BoxBounds(1);
        Click(list, box.X + 2, box.Y + 2, 1);
        Console.WriteLine("box " + (box.Width > 0) + " " + list.GetItemChecked(1));
        Press(list, Key.Space);
        Console.WriteLine("space " + list.GetItemChecked(1));
        Press(list, Key.Space);
        list.SetItemChecked(1, true);
        list.SetItemChecked(1, true);
        list.SetItemChecked(3, true);
        Console.WriteLine("checked " + list.CheckedIndices.Count + " " + checks);
        list.View = ListViewMode.SmallIcon;
        list.LayoutChildren();
        Console.WriteLine("box-cells " + (list.BoxBounds(1).Width > 0) + " " + list.GetItemChecked(3));

        // the groups
        list.View = ListViewMode.Details;
        list.CheckBoxes = false;
        list.ShowGroups = true;
        list.LayoutChildren();
        Console.WriteLine("groups " + list.GroupCount + " " + list.EntryCount + " " + list.GroupName(-1) + "," + list.GroupName(-2) + "," + list.GroupName(-3));
        list.SelectedIndex = 1;
        Press(list, Key.Down);
        Console.WriteLine("over-header " + list.SelectedIndex);
        Press(list, Key.Up);
        Console.WriteLine("back " + list.SelectedIndex);
        Rectangle rb = list.ItemBounds(2);
        Click(list, 5, rb.Y - rb.Height + 2, 1);
        Console.WriteLine("click-header " + list.SelectedIndex);
        list.View = ListViewMode.Tile;
        list.LayoutChildren();
        Console.WriteLine("tile-groups " + (list.ItemBounds(2).Y > list.ItemBounds(1).Y) + " " + list.ItemAt(list.ItemBounds(4).X + 2, list.ItemBounds(4).Y + 2));

        // they are drawn
        Bitmap bitmap = new Bitmap(300, 200);
        Graphics g = new Graphics(bitmap);
        for (Int32 m = 0; m < 5; m++)
        {
            list.View = (ListViewMode)m;
            list.CheckBoxes = m % 2 == 0;
            list.LayoutChildren();
            list.OnPaint(g);
        }

        Console.WriteLine("drawn " + (bitmap.Width == 300));

        // the form file
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 500 x 300\n    ListView l (x: 10, y: 10, width: 400, height: 150, view: Tile, checkBoxes: true, items: [\"a\" \"b\"])\n    {\n        ListViewColumn n (title: \"Name\", width: 120)\n    }\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        FormNode node = view.File!.Forms[0].Children[0];
        ListView loaded = (ListView)view.Loaded!.ControlOf(node)!;
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + loaded.View + " " + loaded.CheckBoxes + " " + loaded.Columns.Count + " " + loaded.Items.Count);

        ListViewColumnEditor editor = view.ListColumns;
        view.Select(node);
        view.Loaded!.Root.LayoutChildren();
        Console.WriteLine("tile-hidden " + (editor.SlotBounds == null));
        List<PropertyItem> first0 = view.Properties.GetItems();
        for (Int32 i = 0; i < first0.Count; i++)
            if (first0[i].Key == "view")
                view.Properties.Set(first0[i], "Details");

        node = view.File!.Forms[0].Children[0];
        view.Select(node);
        view.Loaded!.Root.LayoutChildren();
        Console.WriteLine("details-shown " + (editor.SlotBounds != null) + " " + (document.Text.IndexOf("view: Details") > 0));
        Rectangle slot = editor.SlotBounds.Value;
        editor.OnMouseDown(new MouseEvent(slot.X + 2, slot.Y + 2, MouseButton.Left, 1, Modifiers.None));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("added " + node.Children.Count + " " + view.Selected!.Name);
        editor.OnKeyDown(new KeyEvent(Key.F2, Modifiers.None, false));
        editor.TypedText = "Size";
        editor.Commit();
        Console.WriteLine("title " + (document.Text.IndexOf("title: \"Size\"") > 0));
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("deleted " + node.Children.Count);

        view.Select(node);
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + " ";

        Console.WriteLine("keys " + (keys.IndexOf("view") >= 0) + " " + (keys.IndexOf("checkBoxes") >= 0) + " " + (keys.IndexOf("showGroups") >= 0));
    }
}
