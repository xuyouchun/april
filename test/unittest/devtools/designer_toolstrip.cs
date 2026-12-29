/* EXPECT
loaded 0 3 3 True Save FolderOpen True
hidden True True
shown True True True True
kinds-menu 8
added 4 toolItem1 True
text True False
moved toolItem1 b
neighbour sep
separator 5 toolItem2 toolItem2
deleted 4
again 0 4 Cut
dock top fill True
kinds 0 Label SplitButton DropDownButton ComboBox* TextBox* ProgressBar*
hosted True True True 3
classes True True True True True
item (Name) icon image showIcon showText text tip checked enabled onClick!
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
using System.Forms.ToolItems;
using April.Ide.Core;
using April.Ide.Designer;
using April.DevTools.Controls;

// The tool strips of a form: the nodes ToolStrip, ToolItem and ToolStripContainer are made by the loader, the items are edited over the strip (ToolStripEditor), and a strip that is
// dropped in a container is docked at its top.
class Program
{
    static FormNode Find(FormNode parent, String name)
    {
        for (Int32 i = 0; i < parent.Children.Count; i++)
        {
            if (parent.Children[i].Name == name)
                return parent.Children[i];

            for (Int32 k = 0; k < parent.Children[i].Children.Count; k++)
                if (parent.Children[i].Children[k].Name == name)
                    return parent.Children[i].Children[k];
        }

        throw new Exception("no " + name);
    }

    static FormNode Strip(FormDesignerView view) => Find(Find(view.File!.Forms[0], "box"), "ts");

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-toolstrip", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    ToolStripContainer box (dock: fill)\n    {\n        ToolStrip ts (dock: top)\n        {\n            ToolItem a (icon: FolderOpen, tip: \"Open\")\n            ToolItem sep (text: \"-\")\n            ToolItem b (text: \"Save\", showIcon: false)\n        }\n        Panel body (dock: fill)\n    }\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        LoadedForm loaded = view.Loaded!;
        ToolStrip ts = (ToolStrip)loaded.ControlOf(Strip(view))!;
        Console.WriteLine("loaded " + loaded.Problems.Count + " " + loaded.Components.Count + " " + ts.Count + " " + ts[1].IsSeparator + " " + ts[2].Text + " " + ts[0].Icon + " " + ts.Draggable);

        // the editor shows the items of the selected strip
        ToolStripEditor editor = view.Strips;
        Console.WriteLine("hidden " + (editor.ShownStrip == null) + " " + (editor.BoundsOf(Find(Strip(view), "a")) == null));
        view.Select(Strip(view));
        Console.WriteLine("shown " + (editor.ShownStrip != null) + " " + (editor.BoundsOf(Find(Strip(view), "a")) != null) + " " + (editor.BoundsOf(Find(Strip(view), "b")) != null) + " " + (editor.SlotBounds != null));

        // a click on the plus adds a button, that is selected
        Rectangle? slotN = editor.SlotBounds;
        Rectangle slot = slotN.Value;
        editor.OnMouseDown(new MouseEvent(slot.X + 2, slot.Y + 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("kinds-menu " + FormDesignerView.ToolItemKinds.Length);
        view.AddToolItem(Strip(view), -1, "Button");
        Console.WriteLine("added " + Strip(view).Children.Count + " " + view.Selected!.Name + " " + (document.Text.IndexOf("ToolButton toolItem1 (icon: Tool, tip: \"Button\")") >= 0));

        // its text
        editor.OnKeyDown(new KeyEvent(Key.F2, Modifiers.None, false));
        editor.TypedText = "Cut";
        editor.Commit();
        Console.WriteLine("text " + (document.Text.IndexOf("toolItem1 (icon: Tool, tip: \"Button\", text: \"Cut\", showText: true)") >= 0) + " " + editor.IsTyping);

        // the order, with the keys
        view.Select(Find(Strip(view), "toolItem1"));
        editor.OnKeyDown(new KeyEvent(Key.Left, Modifiers.Control, false));
        Console.WriteLine("moved " + Strip(view).Children[2].Name + " " + Strip(view).Children[3].Name);
        editor.OnKeyDown(new KeyEvent(Key.Left, Modifiers.None, false));
        Console.WriteLine("neighbour " + view.Selected!.Name);

        // a separator before the item
        editor.OnKeyDown(new KeyEvent(Key.Insert, Modifiers.None, false));
        Console.WriteLine("separator " + Strip(view).Children.Count + " " + Strip(view).Children[1].Name + " " + view.Selected!.Name);

        // Delete
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        Console.WriteLine("deleted " + Strip(view).Children.Count);

        // the strip is made again with the items
        ts = (ToolStrip)view.Loaded!.ControlOf(Strip(view))!;
        Console.WriteLine("again " + view.Loaded!.Problems.Count + " " + ts.Count + " " + ts[2].Text);

        // a control that is put in the container is docked: a strip at the top, the others fill
        view.Select(Find(view.File!.Forms[0], "box"));
        view.AddToSelection("ToolStrip");
        view.AddToSelection("Button");
        FormNode box = Find(view.File!.Forms[0], "box");
        Console.WriteLine("dock " + box.Children[box.Children.Count - 2].Property("dock")!.Value.Source + " " + box.Children[box.Children.Count - 1].Property("dock")!.Value.Source + " " + (box.Children[box.Children.Count - 1].Property("x") == null));

        // the other kinds of item
        String[] kinds = new String[] { "Label", "SplitButton", "DropDownButton", "ComboBox", "TextBox", "ProgressBar" };
        for (Int32 i = 0; i < kinds.Length; i++)
            view.AddToolItem(Strip(view), -1, kinds[i]);

        ts = (ToolStrip)view.Loaded!.ControlOf(Strip(view))!;
        String made = "";
        for (Int32 i = ts.Count - 6; i < ts.Count; i++)
            made += ts[i].Kind + (ts[i].HostControl != null ? "*" : "") + " ";

        Console.WriteLine("kinds " + view.Loaded!.Problems.Count + " " + made.Trim());
        ToolItem combo = ts[ts.Count - 3];
        Console.WriteLine("hosted " + (combo.HostControl is ComboBox) + " " + (ts[ts.Count - 2].HostControl is TextBox) + " " + (ts[ts.Count - 1].HostControl is ProgressBar) + " " + ts.Controls.Count);

        // the old way of writing the items (ToolItem a (...), text "-" is a line) makes the classes of System.Forms.ToolItems
        Console.WriteLine("classes " + (ts[0] is ToolButton) + " " + (ts[1] is ToolSeparator) + " " + (ts[2] is ToolButton) + " " + (ts[ts.Count - 5] is ToolSplitButton) + " " + (ts[ts.Count - 4] is ToolMenuButton));

        // the properties of an item
        view.Select(Find(Strip(view), "a"));
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + (items[i].IsEvent ? "!" : "") + " ";

        Console.WriteLine("item " + keys.Trim());
    }
}
