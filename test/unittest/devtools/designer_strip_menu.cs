/* EXPECT
loaded 0 True 2 1 True
shown True True True True
plain True
added 3 byeMenuItem byeMenuItem
sub True True
created ToolDropDownButton True
typing True
renaming True True plain
renamed openButton
row (Name) openButton
set saveButton
menu item True hi
count 3
*/

import System;
import System.Drawing;
import System.Forms;
import April.Ide.Core;
import April.Ide.Designer;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.Forms.ToolItems;
using April.Ide.Core;
using April.Ide.Designer;

// The drop-down menu of a split button or a drop-down button of a tool strip is edited under the button, as the menus are: the items of the node ToolItem are its menu.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-strip-menu", "null");

        String text = "form F : Window\n{\n    size: 500 x 400\n    ToolStrip bar (dock: top)\n    {\n        ToolButton plain (icon: Tool)\n        ToolSplitButton split (icon: Tool)\n        {\n            MenuItem hi (text: \"Hi\")\n            MenuItem hello (text: \"Hello\")\n            {\n                MenuItem sub (text: \"Sub\")\n            }\n        }\n    }\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        LoadedForm loaded = view.Loaded!;
        FormNode strip = view.File!.Forms[0].Children[0];
        FormNode split = strip.Children[1];
        ToolStrip bar = (ToolStrip)loaded.ControlOf(strip)!;
        ToolSplitButton item = (ToolSplitButton)bar[1];
        Console.WriteLine("loaded " + loaded.Problems.Count + " " + (item.DropDown != null) + " " + item.DropDown!.Items.Count + " " + item.DropDown!.Items[1].Count + " " + (bar[0] is ToolButton));

        // the menu is shown under the button while it, or one of its items, is selected
        MenuEditor editor = view.Menus;
        view.Select(split);
        Rectangle? button = view.Strips.BoundsOf(split);
        Rectangle? hi = editor.BoundsOf(split.Children[0]);
        Rectangle? slot = editor.SlotOf(split);
        Console.WriteLine("shown " + (hi != null) + " " + (slot != null) + " " + (hi!.Value.X == button!.Value.X) + " " + (hi!.Value.Y >= button!.Value.Bottom));

        // a button that has no menu shows none
        view.Select(strip.Children[0]);
        Console.WriteLine("plain " + (editor.BoundsOf(split.Children[0]) == null));

        // a new item is typed in the place at the end
        view.Select(split);
        editor.BeginNew(split);
        editor.TypedText = "Bye";
        editor.Commit();
        split = view.File!.Forms[0].Children[0].Children[1];
        Console.WriteLine("added " + split.Children.Count + " " + split.Children[2].Name + " " + view.Selected!.Name);
        editor.Cancel();

        // the sub list of an item
        view.Select(split.Children[1].Children[0]);
        Console.WriteLine("sub " + (editor.BoundsOf(split.Children[1].Children[0]) != null) + " " + (editor.SlotOf(split.Children[1]) != null));

        // a new split button has an empty menu: the place to type is there
        strip = view.File!.Forms[0].Children[0];
        view.AddToolItem(strip, -1, "DropDownButton");
        FormNode created = view.Selected!;
        Console.WriteLine("created " + created.TypeName + " " + (editor.SlotOf(created) != null));

        // the keys: Enter on the button begins a new item
        editor.OnKeyDown(new KeyEvent(Key.Enter, Modifiers.None, false));
        Console.WriteLine("typing " + editor.IsTyping);
        editor.Cancel();

        // the name of a button is changed in place (F2 on the form, Rename of the menu of the button) and in the properties
        view.Select(view.File!.Forms[0].Children[0].Children[0]);
        view.Rename();
        Console.WriteLine("renaming " + view.IsRenaming + " " + view.RenameBox.Visible + " " + view.RenameBox.Text);
        view.RenameBox.Text = "openButton";
        view.CommitRename();
        Console.WriteLine("renamed " + view.File!.Forms[0].Children[0].Children[0].Name);
        FormPropertySource source = new FormPropertySource(view);
        PropertyItem first = source.GetItems()[0];
        Console.WriteLine("row " + first.Key + " " + first.Value);
        source.Set(first, "saveButton");
        Console.WriteLine("set " + view.File!.Forms[0].Children[0].Children[0].Name);
        view.Select(view.File!.Forms[0].Children[0].Children[1].Children[0]);
        view.Rename();
        Console.WriteLine("menu item " + view.IsRenaming + " " + view.RenameBox.Text);
        view.CancelRename();

        // the loader: the compiled code puts the items in the menu of the button
        Console.WriteLine("count " + ((ToolSplitButton)((ToolStrip)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0])!)[1]).DropDown!.Items.Count);
    }
}
