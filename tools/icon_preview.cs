// The preview of the icons of System.Forms (Icons.cs): every icon at 16, 24 and 32 pixels, on the light and on the dark theme.
//
//     april run tools/icon_preview.cs bin/lib/System.Drawing.apl bin/lib/System.Forms.apl             a window
//     april run tools/icon_preview.cs bin/lib/System.Drawing.apl bin/lib/System.Forms.apl -- out.png  only the picture, in a file (no window)
//     (the argument --scale 2 makes the icons twice as big in the picture)

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;

class SheetView : Control
{
    public Bitmap Image;

    public override void OnPaint(Graphics g)
    {
        g.DrawImage(Image, 0, 0);
    }
}

class Program
{
    const Int32 Columns = 8, CellWidth = 112, CellHeight = 84;

    static Bitmap Sheet(Boolean dark, Int32 scale)
    {
        Theme t = Theme.Create(dark, 1.0f);
        Int32 count = Icons.Count;
        Int32 rows = (count + Columns - 1) / Columns;
        Int32 width = Columns * CellWidth * scale, height = (rows * CellHeight + 36) * scale;

        Bitmap bitmap = new Bitmap(width, height);
        Graphics g = new Graphics(bitmap);
        g.Clear(t.Window);

        Font font = Font.Builtin(10);
        g.DrawString(dark ? "dark" : "light", font, t.Text, 8 * scale, 8 * scale);

        for (Int32 i = 0; i < count; i++)
        {
            Int32 x = (i % Columns) * CellWidth * scale, y = (36 + (i / Columns) * CellHeight) * scale;

            g.FillRectangle(t.Panel, x + 2 * scale, y + 2 * scale, (CellWidth - 4) * scale, (CellHeight - 4) * scale);

            IconKind kind = (IconKind)i;
            Int32 px = x + 12 * scale;
            Icons.Draw(g, kind, px, y + 10 * scale, 16 * scale, t.Text);
            Icons.Draw(g, kind, px + 30 * scale, y + 10 * scale, 24 * scale, t.Text);
            Icons.Draw(g, kind, px + 64 * scale, y + 10 * scale, 32 * scale, t.Text);
            g.DrawString(kind.ToString(), font, t.TextDisabled, x + 10 * scale, y + 60 * scale);
        }

        return bitmap;
    }

    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        String png = null;
        Int32 scale = 1;

        for (Int32 i = 0; i < args.Length; i++)
        {
            if (args[i] == "--scale" && i + 1 < args.Length)
                scale = Int32.Parse(args[++i]);
            else
                png = args[i];
        }

        Bitmap light = Sheet(false, scale), dark = Sheet(true, scale);
        Bitmap both = new Bitmap(light.Width + dark.Width, light.Height);
        Graphics g = new Graphics(both);
        g.DrawImage(light, 0, 0);
        g.DrawImage(dark, light.Width, 0);

        if (png != null)
        {
            Png.Save(both, png);
            Console.WriteLine("saved " + png + " " + both.Width + "x" + both.Height);
            return 0;
        }

        Application.Initialize("icons");
        Window w = new Window("Icons", both.Width, both.Height);
        SheetView view = new SheetView();
        view.Image = both;
        view.Dock = Dock.Fill;
        w.Controls.Add(view);
        w.Show();
        Application.Run(w);
        return 0;
    }
}
