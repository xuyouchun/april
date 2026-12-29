/* EXPECT
tree icon False picture True
tree drawn True
list drawn True
tool drawn True
key and index True True False
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.ToolItems;

// An ImageList gives its pictures to the nodes of a TreeView, the items of a ListView and the buttons of a ToolStrip (by position or by key); what is drawn has the color of the picture.
class Program
{
    static Boolean HasColor(Bitmap buffer, Rectangle area, Color c)
    {
        for (Int32 y = area.Y; y < area.Bottom; y++)
            for (Int32 x = area.X; x < area.Right; x++)
                if (buffer.GetPixel(x, y) == c)
                    return true;

        return false;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("imagelists", "null");

        Color magenta = Color.FromArgb(255, 0, 255);
        Bitmap pic = new Bitmap(16, 16);
        pic.Clear(magenta);
        ImageList images = new ImageList();
        images.Add("pink", pic);
        images.Add("other", pic);

        Window w = new Window("w", 400, 300);
        TreeView tree = new TreeView();
        tree.SetBounds(0, 0, 200, 100);
        TreeNode node = new TreeNode("one");
        tree.Nodes.Add(node);
        ListView list = new ListView();
        list.Columns.Add(new ListViewColumn("Name", 150));
        ListViewItem item = new ListViewItem("a");
        item.ImageKey = "pink";
        list.Items.Add(item);
        list.SetBounds(0, 110, 200, 100);
        ToolStrip bar = new ToolStrip();
        bar.SetBounds(0, 220, 200, 32);
        ToolItem tool = new ToolButton(IconKind.Plus, "tip");
        tool.ImageIndex = 1;
        bar.Add(tool);
        w.Controls.Add(tree);
        w.Controls.Add(list);
        w.Controls.Add(bar);
        w.Show();

        Boolean before = node.HasIcon;
        node.ImageIndex = 0;
        tree.ImageList = images;
        list.ImageList = images;
        bar.ImageList = images;
        Console.WriteLine("tree icon " + before + " picture " + node.HasIcon);

        Application.RunUntilIdle(50);
        w.Flush();
        Console.WriteLine("tree drawn " + HasColor(w.BackBuffer, new Rectangle(0, 0, 200, 100), magenta));
        Console.WriteLine("list drawn " + HasColor(w.BackBuffer, new Rectangle(0, 110, 200, 100), magenta));
        Console.WriteLine("tool drawn " + HasColor(w.BackBuffer, new Rectangle(0, 220, 200, 32), magenta));
        Console.WriteLine("key and index " + (images.Find(0, "other") != null) + " " + (images.Find(1, "") != null) + " " + (images.Find(5, "") != null));
    }
}
