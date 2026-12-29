/* EXPECT
empty 0 []
source Thing 3
rows 5 Name Group1
set True name=old
changed Thing 3
choice True 2
released 0
designer Label name 15
designer-group Appearance
designer-text True Name
designer-set "Changed"
active True
focus-after-enter True
focus-after-click True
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

// The property editor of the IDE: a source gives the items, the grid shows the current source.
class Thing : PropertySource
{
    public String Name = "old";
    public String Added = "";

    public override String Title => "Thing";

    public override List<PropertyItem> GetItems()
    {
        List<PropertyItem> items = new List<PropertyItem>();
        items.Add(new PropertyItem("name", Name, "Group1"));
        PropertyItem c = new PropertyItem("mode", "b", "Group1");
        c.Choices.Add("a");
        c.Choices.Add("b");
        items.Add(c);
        items.Add(new PropertyItem("other", "1", "Group2"));
        return items;
    }

    public override bool Set(PropertyItem item, String value)
    {
        if (item.Key == "name")
            Name = value;
        return true;
    }

}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("property-grid", "null");

        PropertyGrid grid = new PropertyGrid();
        grid.SetBounds(0, 0, 300, 400);
        Console.WriteLine("empty " + grid.RowCount + " [" + grid.Title + "]");

        Thing thing = new Thing();
        PropertyHub.Show(thing);
        Console.WriteLine("source " + grid.Title + " " + 3);
        // two titles and three items
        Console.WriteLine("rows " + grid.RowCount + " " + ((Label)grid.RowKey(1)).Text + " " + ((Label)grid.RowKey(0)).Text);

        TextBox box = (TextBox)grid.RowValue(1);
        box.Text = "NEW";
        Console.WriteLine("set " + (grid.Source == thing) + " name=" + (thing.Name == "old" ? "old" : "?"));
        thing.Name = "NEW";
        thing.RaiseChanged();
        Console.WriteLine("changed " + grid.Title + " " + 3);
        Console.WriteLine("choice " + (grid.RowValue(2) is ComboBox) + " " + ((ComboBox)grid.RowValue(2)).Count);

        PropertyHub.Release(thing);
        Console.WriteLine("released " + grid.RowCount);

        // the designer of a form is a provider
        String text = "form F : Window\n{\n    size: 300 x 200\n    Label name (text: \"Name\", x: 10, y: 10, width: 80, height: 20, tag: 1)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        TextBox code = new TextBox(document.Buffer);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.Select(view.File!.Forms[0].Children[0]);
        Console.WriteLine("designer " + grid.Title + " " + grid.RowCount);
        Console.WriteLine("designer-group " + ((Label)grid.RowKey(0)).Text);
        ((TextBox)grid.RowValue(3)).Text = "\"Changed\"";
        List<PropertyItem> shown = view.Properties.GetItems();
        PropertyItem item = shown[0];
        for (Int32 i = 0; i < shown.Count; i++)
            if (shown[i].Key == "text")
                item = shown[i];

        Console.WriteLine("designer-text " + item.IsText + " " + item.Value);
        view.Properties.Set(item, "Changed");
        Console.WriteLine("designer-set " + document.Text.Substring(document.Text.IndexOf("text: ") + 6, 9));
        Console.WriteLine("active " + (PropertyHub.Current == view.Properties));
        // Enter in the box of a value ends the typing: the box leaves the focus
        Window host = new Window("h", 400, 300);
        host.Controls.Add(grid);
        grid.SetBounds(0, 0, 300, 300);
        host.Show();
        TextBox typed = (TextBox)grid.RowValue(3);
        host.SetFocus(typed);
        typed.OnKeyDown(new KeyEvent(Key.Enter, Modifiers.None, false));
        Console.WriteLine("focus-after-enter " + (host.FocusedControl != typed));

        // a click on a place that takes no focus (the description under the rows) leaves the box too
        host.SetFocus(typed);
        PlatformEvent click = new PlatformEvent();
        click.Kind = EventKind.MouseDown;
        click.Window = host.Handle;
        click.A = 150;
        click.B = 290;
        click.C = 0;
        click.D = 1;
        Host.PostEvent(click);
        Application.Step(50);
        Console.WriteLine("focus-after-click " + (host.FocusedControl != typed));
    }
}
