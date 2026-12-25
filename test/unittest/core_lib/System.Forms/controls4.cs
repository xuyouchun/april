/* EXPECT
short list v False h False
wide list v False h True scrollX 0
shift wheel moved True
side wheel back True
many rows v True h True
list rows need room: 8 True
tree v False h True
tree arrow after scroll True
no bar by default False
copy list [beta]
copy tree [root]
copy label [text of the label]
label menu Copy True
label empty False
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The bar below of the lists (RowsControl.ContentWidth), and Ctrl+C (Control.GetCopyText).
class Program
{
    static Window W;

    static Void Post(EventKind k, Int32 a, Int32 b, Int32 c, Int32 d, Modifiers m)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = m;
        Host.PostEvent(e);
    }

    static Void Key(Key key, Modifiers m)
    {
        Post(EventKind.KeyDown, (Int32)key, 0, 0, 0, m);
        Post(EventKind.KeyUp, (Int32)key, 0, 0, 0, m);
        Application.Step(0);
    }

    static Void Wheel(Control c, Int32 x, Int32 y, Int32 notches, Modifiers m)
    {
        Rectangle b = c.AbsoluteBounds;
        Post(EventKind.MouseMove, b.X + x, b.Y + y, 0, 0, Modifiers.None);
        Post(EventKind.MouseWheel, b.X + x, b.Y + y, 0, notches * 120, m);
        Application.Step(0);
    }

    static Void Click(Control c, Int32 x, Int32 y, Int32 clicks)
    {
        Rectangle b = c.AbsoluteBounds;
        Post(EventKind.MouseMove, b.X + x, b.Y + y, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, b.X + x, b.Y + y, 0, clicks, Modifiers.None);
        Post(EventKind.MouseUp, b.X + x, b.Y + y, 0, 1, Modifiers.None);
        Application.Step(0);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("controls4", "null");

        W = new Window("Form4", 640, 400);

        ListBox list = new ListBox();
        list.HorizontalScroll = true;
        list.SetBounds(0, 0, 200, 120);
        list.Add("alpha");
        list.Add("beta");
        W.Controls.Add(list);
        Application.Step(0);
        Console.WriteLine("short list v " + list.HasVerticalBar + " h " + list.HasHorizontalBar);

        list.Add("a very long item that is much wider than the list that shows it, so that a bar below is needed");
        Application.Step(0);
        Console.WriteLine("wide list v " + list.HasVerticalBar + " h " + list.HasHorizontalBar + " scrollX " + list.ScrollX);

        Wheel(list, 20, 20, -1, Modifiers.Shift);
        Console.WriteLine("shift wheel moved " + (list.ScrollX > 0));
        Wheel(list, 20, 20, 1, Modifiers.Shift);
        Console.WriteLine("side wheel back " + (list.ScrollX == 0));

        for (Int32 i = 0; i < 20; i++)
            list.Add("row " + i);

        Application.Step(0);
        Console.WriteLine("many rows v " + list.HasVerticalBar + " h " + list.HasHorizontalBar);
        Console.WriteLine("list rows need room: " + list.PageRows + " " + (list.ViewHeight < list.Height));

        // a tree: the width is the one of the deepest node
        TreeView tree = new TreeView();
        tree.SetBounds(220, 0, 200, 120);
        TreeNode root = new TreeNode("root");
        TreeNode child = new TreeNode("child with a very long name that does not fit in the tree at all, however wide it is");
        root.Add(child);
        child.Add(new TreeNode("leaf"));
        tree.Nodes.Add(root);
        root.Expanded = true;
        W.Controls.Add(tree);
        Application.Step(0);
        Console.WriteLine("tree v " + tree.HasVerticalBar + " h " + tree.HasHorizontalBar);

        // the arrow of a node is found where it is drawn, also when the view is moved to the right
        tree.ScrollX = 6;
        child.Expanded = false;
        Application.Step(0);
        Int32 arrow = tree.Theme.Px(4) + 1 * tree.Theme.Px(16) + tree.Theme.Px(8) - tree.ScrollX;
        Click(tree, arrow, tree.RowHeight + tree.RowHeight / 2, 1);
        Console.WriteLine("tree arrow after scroll " + child.Expanded);

        ListBox plain = new ListBox();
        plain.SetBounds(440, 0, 100, 60);
        plain.Add("a very long item that is wider than the list");
        W.Controls.Add(plain);
        Application.Step(0);
        Console.WriteLine("no bar by default " + plain.HasHorizontalBar);

        // Ctrl+C: the selected item of the list that has the focus
        list.SelectedIndex = 1;
        list.Focus();
        Host.SetClipboardText("");
        Key(Key.C, Modifiers.Control);
        Console.WriteLine("copy list [" + Host.GetClipboardText() + "]");

        tree.SelectedNode = root;
        tree.Focus();
        Key(Key.C, Modifiers.Control);
        Console.WriteLine("copy tree [" + Host.GetClipboardText() + "]");

        Label label = new Label("text of the label");
        label.Copyable = true;
        label.SetBounds(0, 150, 300, 20);
        W.Controls.Add(label);
        Application.Step(0);
        Host.SetClipboardText("");
        label.ContextMenu!.Show(label, 4, 4);
        MenuItem copy = label.ContextMenu!.Items[0];
        copy.PerformClick();
        Console.WriteLine("copy label [" + Host.GetClipboardText() + "]");
        Console.WriteLine("label menu " + copy.Text + " " + copy.Enabled);
        label.Text = "";
        label.ContextMenu!.Show(label, 4, 4);
        Console.WriteLine("label empty " + label.ContextMenu!.Items[0].Enabled);
        label.ContextMenu!.Close();

        W.Close();
        Application.Step(0);
    }
}
