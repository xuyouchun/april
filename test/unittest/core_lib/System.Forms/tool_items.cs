/* EXPECT
classes Button Label SplitButton DropDownButton Separator ComboBox TextBox ProgressBar
flags True True False False
hosted True True True 3
custom 1 1 True
click 1 1
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.Forms.ToolItems;

// An item of a tool strip is a class: it is measured, drawn and clicked by itself, so a class that derives from ToolItem makes an item of another look.
class Mark : ToolItem
{
    public Int32 Painted, Released;

    public override ToolItemKind Kind => ToolItemKind.Button;
    public override Int32 Measure(ToolStrip strip) => 40;

    public override void Paint(ToolStrip strip, Graphics g, Rectangle r, Boolean hover, Boolean pressed)
    {
        Painted++;
        g.FillRectangle(Color.FromArgb(255, 0, 0), r.X, r.Y, r.Width, r.Height);
    }

    public override void Release(ToolStrip strip, Rectangle r, Boolean onArrow, Boolean arrowPressed)
    {
        Released++;
        PerformClick();
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        ToolItem[] items = new ToolItem[] { new ToolButton(), new ToolLabel("x"), new ToolSplitButton(), new ToolDropDownButton(), new ToolSeparator(), new ToolComboBox(), new ToolTextBox(), new ToolProgressBar() };
        String kinds = "";
        for (Int32 i = 0; i < items.Length; i++)
            kinds += items[i].Kind + " ";

        Console.WriteLine("classes " + kinds.Trim());
        Console.WriteLine("flags " + items[3].HasArrow + " " + items[4].IsSeparator + " " + items[1].Interactive + " " + items[0].IsHosted);

        ToolStrip strip = new ToolStrip();
        for (Int32 i = 5; i < 8; i++)
            strip.Add(items[i]);

        Console.WriteLine("hosted " + (items[5].HostControl is ComboBox) + " " + (items[6].HostControl is TextBox) + " " + (items[7].HostControl is ProgressBar) + " " + strip.Controls.Count);

        Mark mark = new Mark();
        ToolStrip bar = new ToolStrip();
        Int32 clicked = 0;
        mark.Click += () => { clicked++; };
        bar.Add(mark);
        bar.SetBounds(0, 0, 200, 32);
        Bitmap bitmap = new Bitmap(200, 32);
        bar.OnPaint(new Graphics(bitmap));
        Rectangle r = bar.ItemBounds(0);
        Console.WriteLine("custom " + (r.Width == 40 ? 1 : 0) + " " + mark.Painted + " " + (bitmap.GetRaw(r.X + 5, r.Y + 5) != 0));
        bar.OnMouseDown(new MouseEvent(r.X + 5, r.Y + 5, MouseButton.Left, 1, Modifiers.None));
        bar.OnMouseUp(new MouseEvent(r.X + 5, r.Y + 5, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("click " + clicked + " " + mark.Released);
    }
}
