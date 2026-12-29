/* EXPECT
rows 3 bob,Ann,cy 30,9,100
sort-age 9,30,100
sort-name Ann,bob,cy
sort-desc cy,bob,Ann 0 False
header 9,30,100 1 True
edit True True
edited 10,30,100 1 False
box False
toggle True,True,True 2
readonly False
source Zed,Amy 40,25 False,True
source-sort Amy,Zed Amy
write True 26 False 26
write-bool False
virtual 100000 r99999c1 -1
drawn True
loaded 0 2 Name CheckBox False
hidden True
shown True True True
added 3 dataGridColumn1
title dataGridColumn1 True
deleted 2
item (Name) kind title width readOnly dataProperty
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
using System.Forms.Platform;
using April.Ide.Core;
using April.Ide.Designer;
using April.DevTools.Controls;

public class Person
{
    public String Name { get; set; }
    public Int32 Age { get; set; }
    public Boolean Active { get; set; }

    public Person(String name, Int32 age, Boolean active)
    {
        Name = name;
        Age = age;
        Active = active;
    }
}

// DataGrid: rows of its own, of a list of objects, or of the program (virtual); the header sorts; a cell is edited; the columns of a form file are edited on the header.
class Program
{
    static String Column(DataGrid grid, Int32 col)
    {
        String text = "";
        for (Int32 i = 0; i < grid.RowCount; i++)
            text += (i > 0 ? "," : "") + grid.CellText(i, col);

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-grid", "null");
        ToolboxCatalog.RegisterDefaults();

        // the rows of the grid
        DataGrid grid = new DataGrid();
        grid.SetBounds(0, 0, 400, 200);
        grid.AddColumn("Name", 100);
        grid.AddColumn("Age", 60);
        DataGridColumn flag = grid.AddColumn("On", 40);
        flag.Kind = DataGridColumnKind.CheckBox;
        grid.AddRow("bob", 30, true);
        grid.AddRow("Ann", 9, false);
        grid.AddRow("cy", 100, true);
        grid.LayoutChildren();
        Console.WriteLine("rows " + grid.RowCount + " " + Column(grid, 0) + " " + Column(grid, 1));

        // sorting: numbers as numbers, texts without the case; again: the other way
        grid.SortBy(1, true);
        Console.WriteLine("sort-age " + Column(grid, 1));
        grid.SortBy(0, true);
        Console.WriteLine("sort-name " + Column(grid, 0));
        grid.SortBy(0, false);
        Console.WriteLine("sort-desc " + Column(grid, 0) + " " + grid.SortColumn + " " + grid.SortAscending);

        // the click on the header
        Rectangle h = grid.ColumnBounds(1);
        grid.OnMouseDown(new MouseEvent(h.X + 10, 3, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("header " + Column(grid, 1) + " " + grid.SortColumn + " " + grid.SortAscending);

        // the edit in place and the box
        Int32 changed = 0;
        grid.CellValueChanged += (r, c) => { changed++; };
        grid.SelectedIndex = 0;
        grid.CurrentColumn = 1;
        Console.WriteLine("edit " + grid.BeginEdit() + " " + grid.IsEditing);
        grid.EditBox.Text = "10";
        grid.EndEdit(true);
        Console.WriteLine("edited " + Column(grid, 1) + " " + changed + " " + grid.IsEditing);
        grid.CurrentColumn = 2;
        Console.WriteLine("box " + grid.BeginEdit());
        grid.OnKeyDown(new KeyEvent(Key.Space, Modifiers.None, false));
        grid.SelectedIndex = 0;
        grid.CurrentColumn = 2;
        grid.Toggle(0, 2);
        Console.WriteLine("toggle " + Column(grid, 2) + " " + changed);
        grid.ReadOnly = true;
        grid.CurrentColumn = 0;
        Console.WriteLine("readonly " + grid.BeginEdit());

        // the objects of a list
        DataGrid people = new DataGrid();
        people.SetBounds(0, 0, 400, 200);
        DataGridColumn c0 = people.AddColumn("Name", 100);
        c0.DataProperty = "Name";
        DataGridColumn c1 = people.AddColumn("Age", 60);
        c1.DataProperty = "Age";
        DataGridColumn c2 = people.AddColumn("On", 40);
        c2.DataProperty = "Active";
        c2.Kind = DataGridColumnKind.CheckBox;
        List<Person> list = new List<Person>();
        list.Add(new Person("Zed", 40, false));
        list.Add(new Person("Amy", 25, true));
        people.SetDataSource(list);
        people.LayoutChildren();
        Console.WriteLine("source " + Column(people, 0) + " " + Column(people, 1) + " " + Column(people, 2));
        people.SortBy(1, true);
        Console.WriteLine("source-sort " + Column(people, 0) + " " + ((Person)people.ItemAt(0)!).Name);
        Console.WriteLine("write " + people.SetCellText(0, 1, "26") + " " + list[1].Age + " " + people.SetCellText(0, 1, "x") + " " + list[1].Age);
        people.Toggle(0, 2);
        Console.WriteLine("write-bool " + list[1].Active);

        // the program gives the cells
        DataGrid big = new DataGrid();
        big.SetBounds(0, 0, 400, 200);
        big.AddColumn("A", 100);
        big.AddColumn("B", 100);
        big.VirtualMode = true;
        big.VirtualRowCount = 100000;
        big.CellValueNeeded = (row, col) => "r" + row + "c" + col;
        big.LayoutChildren();
        big.SortBy(0, true);
        Console.WriteLine("virtual " + big.RowCount + " " + big.CellText(99999, 1) + " " + big.SortColumn);

        // it is drawn
        Bitmap bitmap = new Bitmap(400, 200);
        Graphics g = new Graphics(bitmap);
        grid.OnPaint(g);
        people.OnPaint(g);
        Console.WriteLine("drawn " + (bitmap.Width == 400));

        // the form file: the columns are nodes, edited on the header
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 500 x 300\n    DataGrid g (x: 10, y: 10, width: 400, height: 150, allowSort: false)\n    {\n        DataGridColumn a (title: \"Name\", width: 120, dataProperty: \"Name\")\n        DataGridColumn b (title: \"On\", width: 50, kind: CheckBox)\n    }\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        FormNode node = view.File!.Forms[0].Children[0];
        DataGrid loaded = (DataGrid)view.Loaded!.ControlOf(node)!;
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + loaded.Columns.Count + " " + loaded.Columns[0].Title + " " + loaded.Columns[1].Kind + " " + loaded.AllowSort);

        DataGridEditor editor = view.GridColumns;
        Console.WriteLine("hidden " + (editor.ShownGrid == null));
        view.Select(node);
        view.Loaded!.Root.LayoutChildren();
        Rectangle? slotN = editor.SlotBounds;
        Console.WriteLine("shown " + (editor.ShownGrid != null) + " " + (editor.BoundsOf(node.Children[0]) != null) + " " + (slotN != null));
        Rectangle slot = slotN.Value;
        editor.OnMouseDown(new MouseEvent(slot.X + 2, slot.Y + 2, MouseButton.Left, 1, Modifiers.None));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("added " + node.Children.Count + " " + view.Selected!.Name);
        editor.OnKeyDown(new KeyEvent(Key.F2, Modifiers.None, false));
        editor.TypedText = "Age";
        editor.Commit();
        editor.OnKeyDown(new KeyEvent(Key.Left, Modifiers.Control, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("title " + node.Children[1].Name + " " + (document.Text.IndexOf("title: \"Age\"") > 0));
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("deleted " + node.Children.Count);

        view.Select(node.Children[0]);
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + " ";

        Console.WriteLine("item " + keys.Trim());

        Boolean found = false;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (ToolboxCatalog.Entries[i].TypeName == "DataGrid")
                found = ToolboxCatalog.Entries[i].Category == ToolboxCatalog.CommonControls;

        Console.WriteLine("toolbox " + found);
    }
}
