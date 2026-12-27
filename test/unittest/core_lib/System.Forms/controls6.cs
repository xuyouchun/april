/* EXPECT
frame picture True
frame image False
frame label True
frame text False
frame panel True
frame border False
frame group False
design inherited True False
theme own True
theme child True
theme plain False
split wants True False
split moved 1 True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The design mode: a control that is not seen has a dashed frame, the theme can be given to a form, and the bar of a split container answers in the designer.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("controls6", "null");

        PictureBox picture = new PictureBox();
        Console.WriteLine("frame picture " + picture.NeedsDesignFrame);
        picture.Image = new Bitmap(4, 4);
        Console.WriteLine("frame image " + picture.NeedsDesignFrame);
        Label label = new Label();
        Console.WriteLine("frame label " + label.NeedsDesignFrame);
        label.Text = "x";
        Console.WriteLine("frame text " + label.NeedsDesignFrame);
        Panel panel = new Panel();
        Console.WriteLine("frame panel " + panel.NeedsDesignFrame);
        panel.Border = true;
        Console.WriteLine("frame border " + panel.NeedsDesignFrame);
        Console.WriteLine("frame group " + new GroupBox().NeedsDesignFrame);

        Panel root = new Panel();
        Button child = new Button();
        root.Controls.Add(child);
        root.DesignMode = true;
        Console.WriteLine("design inherited " + child.DesignMode + " " + new Button().DesignMode);

        Theme dark = Theme.Create(true, 1.0f);
        root.ThemeOverride = dark;
        Console.WriteLine("theme own " + (root.Theme == dark));
        Console.WriteLine("theme child " + (child.Theme == dark));
        Console.WriteLine("theme plain " + (new Button().Theme == dark));

        SplitContainer split = new SplitContainer();
        split.SetBounds(0, 0, 300, 100);
        split.LayoutChildren();
        int bar = split.SplitterDistance + 1;
        Console.WriteLine("split wants " + split.WantsDesignMouse(bar, 10) + " " + split.WantsDesignMouse(5, 10));
        Int32 moved = 0;
        split.SplitterMoved += () => { moved++; };
        split.OnMouseDown(new MouseEvent(bar, 10, MouseButton.Left, 1, Modifiers.None));
        split.OnMouseMove(new MouseEvent(bar + 40, 10, MouseButton.Left, 1, Modifiers.None));
        split.OnMouseUp(new MouseEvent(bar + 40, 10, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("split moved " + moved + " " + (split.SplitterDistance > bar));
    }
}
