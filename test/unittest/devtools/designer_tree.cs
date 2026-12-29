/* EXPECT
rows 5 A,a1,a2,B,C True 4
box True True
click True B 1
space True 2
cascade TrueTrue 5 5
uncascade False 2
no-box True
edit-off False
edit True B
renamed Bee False 1
cancel Bee False 1
empty Bee 1
before A,a1,a2,Bee,C
dragging True a2 -1
over-A A 0
dropped 1 A,a1,a2,C,Bee C True
before-a1 a1 -1
moved A,C,a1,a2,Bee
into-own True
refused True
no-drag-on-double False
drawn True
loaded 0 2 1 True True True 2
hidden True
shown True True False True
opened True
added 3 treeNode1
text True
order treeNode1 b
child 1 treeNode2
brother 2 treeNode3
deleted 2 0
item (Name) bold checked expanded imageIndex text
tree True True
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

// TreeView: boxes, the rename in place, drag and drop of nodes; the nodes of a form file are edited on the tree.
class Program
{
    static String Shown(TreeView tree)
    {
        String text = "";
        for (Int32 i = 0; i < tree.RowCount; i++)
        {
            TreeNode n = tree.NodeAt(2, i * tree.RowHeight + 2)!;
            text += (i > 0 ? "," : "") + n.Text;
        }

        return text;
    }

    static void Down(TreeView tree, Int32 x, Int32 y, Int32 clicks)
    {
        tree.OnMouseDown(new MouseEvent(x, y, MouseButton.Left, clicks, Modifiers.None));
    }

    static void Press(Control c, Key key)
    {
        c.OnKeyDown(new KeyEvent(key, Modifiers.None, false));
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-tree", "null");
        ToolboxCatalog.RegisterDefaults();

        TreeView tree = new TreeView();
        tree.SetBounds(0, 0, 240, 200);
        TreeNode a = tree.Nodes.Add("A");
        TreeNode b = tree.Nodes.Add("B");
        TreeNode c = tree.Nodes.Add("C");
        a.Add("a1");
        a.Add("a2");
        b.Add("b1");
        a.Expanded = true;
        tree.LayoutChildren();
        Console.WriteLine("rows " + tree.RowCount + " " + Shown(tree) + " " + (a is Component) + " " + (tree.RowOf(c)));

        // the boxes
        List<String> events = new List<String>();
        tree.NodeChecked += (n) => { events.Add(n.Text); };
        tree.CheckBoxes = true;
        tree.LayoutChildren();
        Rectangle box = tree.BoxBounds(b);
        Console.WriteLine("box " + (box.Width > 0) + " " + (tree.TextBounds(b).X > box.X + box.Width));
        Down(tree, box.X + 2, box.Y + 2, 1);
        Console.WriteLine("click " + b.Checked + " " + tree.SelectedNode!.Text + " " + events.Count);
        tree.SelectedNode = c;
        Press(tree, Key.Space);
        Console.WriteLine("space " + c.Checked + " " + tree.CheckedNodes.Count);
        tree.CascadeChecks = true;
        a.Checked = true;
        Console.WriteLine("cascade " + a[0].Checked + a[1].Checked + " " + tree.CheckedNodes.Count + " " + events.Count);
        a.Checked = false;
        Console.WriteLine("uncascade " + a[0].Checked + " " + tree.CheckedNodes.Count);
        tree.CheckBoxes = false;
        Press(tree, Key.Space);
        Console.WriteLine("no-box " + c.Checked);

        // the rename
        Int32 renamed = 0;
        tree.NodeRenamed += (n) => { renamed++; };
        tree.SelectedNode = b;
        Press(tree, Key.F2);
        Console.WriteLine("edit-off " + tree.IsEditing);
        tree.LabelEdit = true;
        Press(tree, Key.F2);
        Console.WriteLine("edit " + tree.IsEditing + " " + tree.EditBox.Text);
        tree.EditBox.Text = "Bee";
        tree.EndEdit(true);
        Console.WriteLine("renamed " + b.Text + " " + tree.IsEditing + " " + renamed);
        Press(tree, Key.F2);
        tree.EditBox.Text = "zzz";
        Press(tree.EditBox, Key.Escape);
        Console.WriteLine("cancel " + b.Text + " " + tree.IsEditing + " " + renamed);
        Press(tree, Key.F2);
        tree.EditBox.Text = "";
        tree.EndEdit(true);
        Console.WriteLine("empty " + b.Text + " " + renamed);

        // the drag
        Console.WriteLine("before " + Shown(tree));
        Int32 rh = tree.RowHeight;
        Int32 dropped = 0;
        tree.NodeDropped += (n) => { dropped++; };
        tree.AllowDrag = true;
        // C (row 4) onto A (row 0): its last node
        Down(tree, 40, 4 * rh + 3, 1);
        tree.OnMouseMove(new MouseEvent(40, 2 * rh, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("dragging " + tree.IsDragging + " " + tree.DropTarget!.Text + " " + tree.DropMode);
        tree.OnMouseMove(new MouseEvent(40, rh / 2, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("over-A " + tree.DropTarget!.Text + " " + tree.DropMode);
        tree.OnMouseUp(new MouseEvent(40, rh / 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("dropped " + dropped + " " + Shown(tree) + " " + tree.SelectedNode!.Text + " " + (c.Parent == a));

        // above a row: before it
        Int32 rowA2 = tree.RowOf(a[1]);
        Down(tree, 40, tree.RowOf(c) * rh + 3, 1);
        tree.OnMouseMove(new MouseEvent(40, tree.RowOf(a[0]) * rh + 1, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("before-a1 " + tree.DropTarget!.Text + " " + tree.DropMode);
        tree.OnMouseUp(new MouseEvent(40, 0, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("moved " + Shown(tree));

        // not into itself or under itself
        Down(tree, 40, 3, 1);
        tree.OnMouseMove(new MouseEvent(40, 1 * rh + 3, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("into-own " + (tree.DropTarget == null));
        tree.OnMouseUp(new MouseEvent(40, 1 * rh + 3, MouseButton.Left, 1, Modifiers.None));

        // refused
        tree.CanDrop = (n, target) => target.Text != "Bee";
        Down(tree, 40, 3, 1);
        tree.OnMouseMove(new MouseEvent(40, tree.RowOf(b) * rh + rh / 2, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("refused " + (tree.DropTarget == null));
        tree.OnMouseUp(new MouseEvent(40, 0, MouseButton.Left, 1, Modifiers.None));
        tree.OnMouseDown(new MouseEvent(40, 3, MouseButton.Left, 2, Modifiers.None));
        Console.WriteLine("no-drag-on-double " + tree.IsDragging);

        // it is drawn
        Bitmap bitmap = new Bitmap(240, 200);
        Graphics g = new Graphics(bitmap);
        tree.CheckBoxes = true;
        Down(tree, 40, 3, 1);
        tree.OnMouseMove(new MouseEvent(40, 3 * rh, MouseButton.Left, 0, Modifiers.None));
        tree.OnPaint(g);
        tree.OnMouseUp(new MouseEvent(40, 3 * rh, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("drawn " + (bitmap.Width == 240));

        // the form file
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 500 x 300\n    TreeView t (x: 10, y: 10, width: 200, height: 200, checkBoxes: true, labelEdit: true)\n    {\n        TreeNode a (text: \"Alpha\")\n        {\n            TreeNode a1 (text: \"One\", checked: true)\n        }\n        TreeNode b (text: \"Beta\", expanded: true)\n    }\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        FormNode node = view.File!.Forms[0].Children[0];
        TreeView loaded = (TreeView)view.Loaded!.ControlOf(node)!;
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + loaded.Nodes.Count + " " + loaded.Nodes[0].Count + " " + loaded.Nodes[0][0].Checked + " " + loaded.CheckBoxes + " " + loaded.LabelEdit + " " + loaded.RowCount);

        TreeNodeEditor editor = view.TreeNodes;
        Console.WriteLine("hidden " + (editor.ShownTree == null));
        view.Select(node);
        view.Loaded!.Root.LayoutChildren();
        Console.WriteLine("shown " + (editor.ShownTree != null) + " " + (editor.BoundsOf(node.Children[0]) != null) + " " + (editor.BoundsOf(node.Children[0].Children[0]) != null) + " " + (editor.SlotBounds != null));

        // a node under a node that is not opened: selecting it opens the node
        view.Select(node.Children[0].Children[0]);
        view.Loaded!.Root.LayoutChildren();
        Console.WriteLine("opened " + (editor.BoundsOf(view.File!.Forms[0].Children[0].Children[0].Children[0]) != null));

        view.Select(node);
        Rectangle slot = editor.SlotBounds.Value;
        editor.OnMouseDown(new MouseEvent(slot.X + 2, slot.Y + 2, MouseButton.Left, 1, Modifiers.None));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("added " + node.Children.Count + " " + view.Selected!.Name);
        editor.OnKeyDown(new KeyEvent(Key.F2, Modifiers.None, false));
        editor.TypedText = "Gamma";
        editor.Commit();
        Console.WriteLine("text " + (document.Text.IndexOf("text: \"Gamma\"") > 0));
        editor.OnKeyDown(new KeyEvent(Key.Up, Modifiers.Control, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("order " + node.Children[1].Name + " " + node.Children[2].Name);
        editor.OnKeyDown(new KeyEvent(Key.Insert, Modifiers.Shift, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("child " + node.Children[1].Children.Count + " " + view.Selected!.Name);
        editor.OnKeyDown(new KeyEvent(Key.Insert, Modifiers.None, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("brother " + node.Children[1].Children.Count + " " + view.Selected!.Name);
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        node = view.File!.Forms[0].Children[0];
        Console.WriteLine("deleted " + node.Children.Count + " " + node.Children[1].Children.Count);

        view.Select(node.Children[0]);
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + " ";

        Console.WriteLine("item " + keys.Trim());
        view.Select(node);
        items = view.Properties.GetItems();
        keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + " ";

        Console.WriteLine("tree " + (keys.IndexOf("cascadeChecks") >= 0) + " " + (keys.IndexOf("allowDrag") >= 0));
    }
}
