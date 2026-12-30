/* EXPECT
tabs 2 selected 0 A shown True B shown False
page fills True status at bottom True
status [ready] [col 1]
view scrollY 0 content y 0
wheel scrollY>0 True content y True
scroll to end True far visible True
list click 3 item 3
list down 4
list end 19 scrolled True
list enter 1
list wheel up 0
check True
check space False
radio False True
combo open True popup True
combo chose 1 green open False
combo escape False
combo outside False selected 1
combo keys 2 open False
combo up 1
tip before True
tip shown [a tool tip]
tip hidden True popup False
tip suppressed True
tab click 1 A shown False B shown True
tab left 0
tab right 1
tree selected src rows 2
tree expand True rows 4
tree down a.cs
tree left -> src
tree collapse False rows 2
tree set node opens parent True rows 4 b.cs
tree arrow False
splitter moved 49 panel2 x True
status [line 7]
closed True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The controls of F2 on the null backend with the built-in font: scrolling, lists, check boxes, the drop-down list, the splitter, the tabs, the tree, the status bar,
// the popups and the tool tips.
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

    static Void ClickAt(Int32 x, Int32 y, Int32 clicks)
    {
        Post(EventKind.MouseMove, x, y, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, x, y, 0, clicks, Modifiers.None);
        Post(EventKind.MouseUp, x, y, 0, 1, Modifiers.None);
        Application.Step(0);
    }

    static Void Click(Control c, Int32 x, Int32 y, Int32 clicks)
    {
        Rectangle b = c.AbsoluteBounds;
        ClickAt(b.X + x, b.Y + y, clicks);
    }

    static Void Wheel(Control c, Int32 x, Int32 y, Int32 notches)
    {
        Rectangle b = c.AbsoluteBounds;
        Post(EventKind.MouseMove, b.X + x, b.Y + y, 0, 0, Modifiers.None);
        Post(EventKind.MouseWheel, b.X + x, b.Y + y, 0, notches * 120, Modifiers.None);
        Application.Step(0);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("controls2", "null");

        W = new Window("Form2", 640, 400);

        StatusBar status = new StatusBar();
        status.AddSection("col 1", 80);
        status.Text = "ready";
        W.Controls.Add(status);

        TabControl tabs = new TabControl();
        tabs.Dock = Dock.Fill;
        TabPage pageA = new TabPage("First");
        TabPage pageB = new TabPage("Second");
        tabs.AddPage(pageA);
        tabs.AddPage(pageB);
        W.Controls.Add(tabs);

        // page A: a scroll view, a list box, check boxes, a combo box
        ScrollView view = new ScrollView();
        view.SetBounds(0, 0, 150, 120);
        view.ContentSize = new Size(150, 600);
        Button far = new Button("far"); far.SetBounds(5, 500, 60, 24);
        view.Content.Controls.Add(far);
        pageA.Controls.Add(view);

        ListBox list = new ListBox();
        list.SetBounds(160, 0, 140, 120);
        for (Int32 i = 0; i < 20; i++)
            list.Add("item " + i);
        pageA.Controls.Add(list);

        CheckBox check = new CheckBox("check");
        check.SetBounds(310, 0, 100, 20);
        pageA.Controls.Add(check);
        RadioButton r1 = new RadioButton("one"); r1.SetBounds(310, 24, 100, 20);
        RadioButton r2 = new RadioButton("two"); r2.SetBounds(310, 48, 100, 20);
        pageA.Controls.Add(r1);
        pageA.Controls.Add(r2);

        ComboBox combo = new ComboBox();
        combo.SetBounds(310, 80, 150, 24);
        combo.Add("red"); combo.Add("green"); combo.Add("blue");
        pageA.Controls.Add(combo);

        Button tipped = new Button("tip");
        tipped.SetBounds(470, 0, 60, 24);
        tipped.ToolTipText = "a tool tip";
        pageA.Controls.Add(tipped);

        // page B: a splitter and a tree
        SplitContainer split = new SplitContainer();
        split.Dock = Dock.Fill;
        pageB.Controls.Add(split);
        TreeView tree = new TreeView();
        tree.Dock = Dock.Fill;
        split.Panel1.Controls.Add(tree);
        TreeNode src = tree.Nodes.Add("src");
        src.Add("a.cs"); src.Add("b.cs");
        TreeNode docs = tree.Nodes.Add("docs");
        docs.Add("readme");

        W.Show();
        Application.Step(0);

        Console.WriteLine("tabs " + tabs.PageCount + " selected " + tabs.SelectedIndex + " A shown " + pageA.Visible + " B shown " + pageB.Visible);
        Console.WriteLine("page fills " + (pageA.Height > 200) + " status at bottom " + (status.AbsoluteBounds.Bottom == W.Height));
        Console.WriteLine("status [" + status.GetSection(0) + "] [" + status.GetSection(1) + "]");

        // the scroll view
        Console.WriteLine("view scrollY " + view.ScrollY + " content y " + view.Content.Y);
        Wheel(view, 20, 20, -2);
        Console.WriteLine("wheel scrollY>0 " + (view.ScrollY > 0) + " content y " + (view.Content.Y == -view.ScrollY));
        view.ScrollTo(0, 100000);
        Console.WriteLine("scroll to end " + (view.ScrollY + 120 >= 600 - 1) + " far visible " + (far.AbsoluteBounds.Bottom <= view.AbsoluteBounds.Bottom + 40));

        // the list box
        Click(list, 10, 3 * list.RowHeight + 2, 1);
        Console.WriteLine("list click " + list.SelectedIndex + " " + list.SelectedItem);
        Key(Platform.Key.Down, Modifiers.None);
        Console.WriteLine("list down " + list.SelectedIndex);
        Key(Platform.Key.End, Modifiers.None);
        Console.WriteLine("list end " + list.SelectedIndex + " scrolled " + (list.FirstVisibleRow > 0));
        Int32 activated = 0;
        list.ItemActivated += () => { activated++; };
        Key(Platform.Key.Enter, Modifiers.None);
        Console.WriteLine("list enter " + activated);
        Wheel(list, 10, 10, 5);
        Console.WriteLine("list wheel up " + list.FirstVisibleRow);

        // the check boxes
        Click(check, 3, 3, 1);
        Console.WriteLine("check " + check.Checked);
        Key(Platform.Key.Space, Modifiers.None);
        Console.WriteLine("check space " + check.Checked);
        Click(r1, 3, 3, 1);
        Click(r2, 3, 3, 1);
        Console.WriteLine("radio " + r1.Checked + " " + r2.Checked);

        // the combo box
        Click(combo, 10, 5, 1);
        Console.WriteLine("combo open " + combo.IsDroppedDown + " popup " + W.HasPopup);
        Rectangle cb = combo.AbsoluteBounds;
        Int32 rowH = combo.Font.Height + 2 * W.Theme.Px(2);
        ClickAt(cb.X + 10, cb.Bottom + W.Theme.BorderWidth + rowH + rowH / 2, 1);
        Console.WriteLine("combo chose " + combo.SelectedIndex + " " + combo.SelectedItem + " open " + combo.IsDroppedDown);
        Click(combo, 10, 5, 1);
        Key(Platform.Key.Escape, Modifiers.None);
        Console.WriteLine("combo escape " + combo.IsDroppedDown);
        Click(combo, 10, 5, 1);
        ClickAt(5, 5, 1);
        Console.WriteLine("combo outside " + combo.IsDroppedDown + " selected " + combo.SelectedIndex);
        Click(combo, 10, 5, 1);
        Key(Platform.Key.Down, Modifiers.None);
        Key(Platform.Key.Enter, Modifiers.None);
        Console.WriteLine("combo keys " + combo.SelectedIndex + " open " + combo.IsDroppedDown);
        W.Focus();
        combo.Focus();
        Key(Platform.Key.Up, Modifiers.None);
        Console.WriteLine("combo up " + combo.SelectedIndex);

        // the tool tip
        Click(tipped, 3, 3, 1);
        Post(EventKind.MouseMove, 1, 1, 0, 0, Modifiers.None);
        Application.Step(0);
        Rectangle tb = tipped.AbsoluteBounds;
        Post(EventKind.MouseMove, tb.X + 5, tb.Y + 5, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("tip before " + (W.ToolTipShown == null));
        Application.Step(900);
        Application.Step(0);
        Console.WriteLine("tip shown [" + W.ToolTipShown + "]");
        Post(EventKind.MouseMove, 1, 1, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("tip hidden " + (W.ToolTipShown == null) + " popup " + W.HasPopup);

        // a control that is being designed: no tip is shown over it
        tipped.DesignMode = true;
        Post(EventKind.MouseMove, 1, 1, 0, 0, Modifiers.None);
        Application.Step(0);
        Post(EventKind.MouseMove, tb.X + 5, tb.Y + 5, 0, 0, Modifiers.None);
        Application.Step(900);
        Application.Step(0);
        Console.WriteLine("tip suppressed " + (W.ToolTipShown == null));
        tipped.DesignMode = false;

        // the tabs, the tree and the splitter
        Click(tabs, 100, 5, 1);
        Console.WriteLine("tab click " + tabs.SelectedIndex + " A shown " + pageA.Visible + " B shown " + pageB.Visible);
        Key(Platform.Key.Left, Modifiers.None);
        Console.WriteLine("tab left " + tabs.SelectedIndex);
        Key(Platform.Key.Right, Modifiers.None);
        Console.WriteLine("tab right " + tabs.SelectedIndex);

        Click(tree, 20, 5, 1);
        Console.WriteLine("tree selected " + tree.SelectedNode.Text + " rows " + tree.RowCount);
        Key(Platform.Key.Right, Modifiers.None);
        Console.WriteLine("tree expand " + src.Expanded + " rows " + tree.RowCount);
        Key(Platform.Key.Down, Modifiers.None);
        Console.WriteLine("tree down " + tree.SelectedNode.Text);
        Key(Platform.Key.Left, Modifiers.None);
        Console.WriteLine("tree left -> " + tree.SelectedNode.Text);
        Key(Platform.Key.Left, Modifiers.None);
        Console.WriteLine("tree collapse " + src.Expanded + " rows " + tree.RowCount);
        tree.SelectedNode = src[1];
        Console.WriteLine("tree set node opens parent " + src.Expanded + " rows " + tree.RowCount + " " + tree.SelectedNode.Text);
        Click(tree, 5, 0 * tree.RowHeight + 2, 1);
        Console.WriteLine("tree arrow " + src.Expanded);

        Int32 before = split.SplitterDistance;
        Rectangle sb = split.AbsoluteBounds;
        Int32 barX = sb.X + before + 1;
        Post(EventKind.MouseMove, barX, sb.Y + 20, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, barX, sb.Y + 20, 0, 1, Modifiers.None);
        Post(EventKind.MouseMove, barX + 50, sb.Y + 20, 0, 0, Modifiers.None);
        Post(EventKind.MouseUp, barX + 50, sb.Y + 20, 0, 1, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("splitter moved " + (split.SplitterDistance - before) + " panel2 x " + (split.Panel2.X == split.SplitterDistance + split.SplitterWidth));

        status.SetSection(1, "line 7");
        Console.WriteLine("status [" + status.GetSection(1) + "]");

        W.Close();
        Console.WriteLine("closed " + W.IsClosed);
        Application.Shutdown();
    }
}
