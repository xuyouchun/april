/* EXPECT
button drawn True
all different True
all drawn True
generic for a plain control True
own image True
override True
size 16 16
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Collections;

class OwnImageControl : Control
{
}

class OverrideControl : Control
{
    public override Bitmap GetIcon(Int32 size, Color color)
    {
        Bitmap b = new Bitmap(size, size);
        new Graphics(b).FillRectangle(Color.Red, 0, 0, size, size);
        return b;
    }
}

// Every control has an icon of its own: the built-in ones draw theirs, a custom control gives an image or overrides GetIcon.
class Program
{
    static Boolean Drawn(Bitmap b)
    {
        for (Int32 y = 0; y < b.Height; y++)
            for (Int32 x = 0; x < b.Width; x++)
                if ((b.GetRaw(x, y) >> 24) != 0)
                    return true;

        return false;
    }

    static Boolean Same(Bitmap a, Bitmap b)
    {
        for (Int32 y = 0; y < a.Height; y++)
            for (Int32 x = 0; x < a.Width; x++)
                if (a.GetRaw(x, y) != b.GetRaw(x, y))
                    return false;

        return true;
    }

    [EntryPoint]
    public static void Main()
    {
        Color c = Color.Black;
        Console.WriteLine("button drawn " + Drawn(new Button().GetIcon(16, c)));

        List<Control> all = new List<Control>();
        all.Add(new Button()); all.Add(new CheckBox()); all.Add(new RadioButton()); all.Add(new ComboBox()); all.Add(new Label());
        all.Add(new PictureBox()); all.Add(new TextBox()); all.Add(new TreeView()); all.Add(new ListBox()); all.Add(new Panel());
        all.Add(new Grid()); all.Add(new StackPanel()); all.Add(new SplitContainer()); all.Add(new TabControl()); all.Add(new ToolStrip());
        all.Add(new StatusBar()); all.Add(new ScrollView());
        all.Add(new ProgressBar()); all.Add(new TrackBar()); all.Add(new NumericUpDown()); all.Add(new GroupBox()); all.Add(new LinkLabel());
        all.Add(new ListView()); all.Add(new DateTimePicker()); all.Add(new MonthCalendar());

        Boolean different = true, drawn = true;
        for (Int32 i = 0; i < all.Count; i++)
        {
            Bitmap a = all[i].GetIcon(16, c);
            if (!Drawn(a))
                drawn = false;

            for (Int32 j = i + 1; j < all.Count; j++)
                if (Same(a, all[j].GetIcon(16, c)))
                    different = false;
        }

        Console.WriteLine("all different " + different);
        Console.WriteLine("all drawn " + drawn);

        Bitmap generic = Icons.Get(IconKind.CtlGeneric, 16, c);
        Console.WriteLine("generic for a plain control " + Same(new OwnImageControl().GetIcon(16, c), generic));

        OwnImageControl own = new OwnImageControl();
        Bitmap mine = new Bitmap(16, 16);
        own.IconImage = mine;
        Console.WriteLine("own image " + (own.GetIcon(16, c) == mine));

        Bitmap o = new OverrideControl().GetIcon(16, c);
        Console.WriteLine("override " + (o.GetRaw(3, 3) != 0));
        Console.WriteLine("size " + o.Width + " " + o.Height);
    }
}
