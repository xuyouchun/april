/* EXPECT
list 3 bob,Ann,cy 0 bob
move 2 cy
first 0 4
bound 3 bob True 30
follow Ann False 9
write Anna True 10 3
sort Anna,bob,cy Anna 0
sort-desc cy,bob,Anna
filter Anna 0 Anna
find 2 -1
grid 3 bob 1 1
click 2 cy
follow-grid 0
edit Bobby Bobby
add 3 4 3 Dan
remove 3 3 2 3
grid-sorted Anna 2
clear 0 -1 0 []
unbind 2
toolbox True
props sort filterProperty filterText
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

// BindingSource: the list and the current object, the view (sort, filter), the bound controls, and a grid that shows it.
class Program
{
    static String Names(BindingSource s)
    {
        String text = "";
        for (Int32 i = 0; i < s.Count; i++)
            text += (i > 0 ? "," : "") + BindingSource.Text(s[i], "Name");

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-binding", "null");
        ToolboxCatalog.RegisterDefaults();

        List<Person> list = new List<Person>();
        list.Add(new Person("bob", 30, true));
        list.Add(new Person("Ann", 9, false));
        list.Add(new Person("cy", 100, true));

        BindingSource source = new BindingSource();
        Int32 currents = 0, lists = 0;
        source.CurrentChanged += () => { currents++; };
        source.ListChanged += () => { lists++; };
        source.SetList(list);
        Console.WriteLine("list " + source.Count + " " + Names(source) + " " + source.Position + " " + BindingSource.Text(source.Current, "Name"));

        // the position
        source.MoveNext();
        source.MoveLast();
        source.MoveNext();
        Console.WriteLine("move " + source.Position + " " + BindingSource.Text(source.Current, "Name"));
        source.MoveFirst();
        source.MovePrevious();
        Console.WriteLine("first " + source.Position + " " + currents);

        // the controls that follow
        TextBox name = new TextBox();
        CheckBox active = new CheckBox();
        TextBox age = new TextBox();
        source.Bind(name, "Text", "Name");
        source.Bind(active, "Checked", "Active");
        source.Bind(age, "Text", "Age");
        Console.WriteLine("bound " + source.BindingCount + " " + name.Text + " " + active.Checked + " " + age.Text);
        source.MoveNext();
        Console.WriteLine("follow " + name.Text + " " + active.Checked + " " + age.Text);

        // the user changes a control: the object is written
        Int32 itemChanges = 0;
        source.ItemChanged += (i) => { itemChanges++; };
        name.Text = "Anna";
        active.Checked = true;
        age.Text = "10";
        age.Text = "x";
        Console.WriteLine("write " + list[1].Name + " " + list[1].Active + " " + list[1].Age + " " + itemChanges);

        // sort and filter make the view; the current object stays
        source.Sort = "Name";
        Console.WriteLine("sort " + Names(source) + " " + BindingSource.Text(source.Current, "Name") + " " + source.Position);
        source.Sort = "Age desc";
        Console.WriteLine("sort-desc " + Names(source));
        source.Sort = "";
        source.FilterProperty = "Name";
        source.FilterText = "N";
        Console.WriteLine("filter " + Names(source) + " " + source.Position + " " + name.Text);
        source.FilterText = "";
        Console.WriteLine("find " + source.Find("Name", "cy") + " " + source.Find("Name", "zz"));

        // the grid
        DataGrid grid = new DataGrid();
        grid.SetBounds(0, 0, 400, 200);
        grid.AddColumn("Name", 100).DataProperty = "Name";
        DataGridColumn ageColumn = grid.AddColumn("Age", 60);
        ageColumn.DataProperty = "Age";
        grid.DataSource = source;
        grid.LayoutChildren();
        Console.WriteLine("grid " + grid.RowCount + " " + grid.CellText(0, 0) + " " + grid.SelectedIndex + " " + source.Position);
        grid.SelectedIndex = 2;
        Console.WriteLine("click " + source.Position + " " + name.Text);
        source.MoveFirst();
        Console.WriteLine("follow-grid " + grid.SelectedIndex);
        grid.SetCellText(0, 0, "Bobby");
        Console.WriteLine("edit " + list[0].Name + " " + name.Text);

        // the list changes
        Person dan = new Person("Dan", 50, false);
        Int32 at = source.Add(dan);
        Console.WriteLine("add " + at + " " + grid.RowCount + " " + grid.SelectedIndex + " " + name.Text);
        source.RemoveCurrent();
        Console.WriteLine("remove " + source.Count + " " + grid.RowCount + " " + source.Position + " " + (list.Count));
        source.Sort = "Age";
        Console.WriteLine("grid-sorted " + grid.CellText(0, 0) + " " + grid.SelectedIndex);
        source.Clear();
        Console.WriteLine("clear " + source.Count + " " + source.Position + " " + grid.RowCount + " [" + name.Text + "]");
        source.Unbind(name);
        Console.WriteLine("unbind " + source.BindingCount);

        // the designer: a component with a sort and a filter
        Boolean found = false;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (ToolboxCatalog.Entries[i].TypeName == "BindingSource")
                found = ToolboxCatalog.Entries[i].IsComponent;

        Console.WriteLine("toolbox " + found);

        List<KnownProperty> props = FormKnown.ForComponent(new BindingSource());
        String keys = "";
        for (Int32 i = 0; i < props.Count; i++)
            keys += props[i].Key + " ";

        Console.WriteLine("props " + keys.Trim());
    }
}
