/* EXPECT
selector True 3 Label name
mode True False rows 13
modified True
default True False
swatch True
describe text [Text] True
fold 5 True
unfold 0
alphabetical 10 BackColor Y
events 5 Click
target ok Button ok 3
button events Click ok_Click
width 200 200
preview 0 True
dark 1 True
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
using April.DevTools.Controls;
using April.Ide.Core;
using April.Ide.Designer;

// The property editor as the window of Visual Studio: the list of the controls, categories or alphabetical, the pages of properties and of events, bold values that are
// not the default, a swatch of the color, the box that says what the property is, the column of names that is dragged.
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
        Application.Initialize("property-grid2", "null");

        PropertyGrid grid = new PropertyGrid();
        grid.SetBounds(0, 0, 320, 500);

        String text = "form F : Window\n{\n    size: 300 x 200\n    Label name (text: \"Name\", x: 10, y: 10, width: 80, height: 20, backColor: #ff0000)\n    Button ok (text: \"OK\", x: 10, y: 40, onClick: ok_Click)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        view.Select(view.File!.Forms[0].Children[0]);
        grid.SetBounds(0, 0, 320, 500);
        grid.LayoutChildren();

        Console.WriteLine("selector " + grid.SelectorShown + " " + grid.TargetCount + " " + grid.Title);
        Console.WriteLine("mode " + grid.Categorized + " " + grid.EventsPage + " rows " + grid.RowCount);
        Int32 t = RowOf(grid, "Text");
        Console.WriteLine("modified " + ((TextBox)grid.RowValue(t)).Font.Bold);
        Int32 e = RowOf(grid, "Enabled");
        Console.WriteLine("default " + (grid.RowValue(e) is ComboBox) + " " + ((ComboBox)grid.RowValue(e)).Font.Bold);
        PropertyValueCell cell = (PropertyValueCell)grid.RowValue(RowOf(grid, "BackColor"));
        Console.WriteLine("swatch " + (cell.Swatch != null));

        grid.SelectKey("text");
        Console.WriteLine("describe " + grid.SelectedKey + " [" + grid.DescribedTitle + "] " + grid.DescribedText.StartsWith("The text"));

        Int32 before = grid.RowCount;
        grid.ToggleGroup("Layout");
        Console.WriteLine("fold " + (before - grid.RowCount) + " " + (RowOf(grid, "X") < 0));
        grid.ToggleGroup("Layout");
        Console.WriteLine("unfold " + (before - grid.RowCount));

        grid.SetMode(false, false);
        Console.WriteLine("alphabetical " + grid.RowCount + " " + ((Label)grid.RowKey(0)).Text + " " + ((Label)grid.RowKey(grid.RowCount - 1)).Text);
        grid.SetMode(true, true);
        Console.WriteLine("events " + grid.RowCount + " " + ((Label)grid.RowKey(0)).Text);
        grid.SetMode(true, false);

        grid.Source!.SelectTarget(2);
        Console.WriteLine("target " + view.Selected!.Name + " " + grid.Title + " " + grid.TargetCount);
        grid.SetMode(true, true);
        Console.WriteLine("button events " + ((Label)grid.RowKey(RowOf(grid, "Click"))).Text + " " + ((TextBox)((PropertyValueCell)grid.RowValue(RowOf(grid, "Click"))).Editor).Text);
        grid.SetMode(true, false);

        grid.SetKeyWidth(200);
        grid.LayoutChildren();
        Console.WriteLine("width " + grid.KeyWidth + " " + grid.RowKey(1).Width);

        // the form is shown in the light theme, not the one of the system; the bar has a choice
        Console.WriteLine("preview " + view.PreviewTheme + " " + (view.Loaded!.Root.Theme.Window.R > 128));
        view.PreviewTheme = 1;
        Console.WriteLine("dark " + view.PreviewTheme + " " + (view.Loaded!.Root.Theme.Window.R < 128));
        view.PreviewTheme = 0;
    }
}
