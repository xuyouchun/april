/* EXPECT
loaded 7 0 True 2
bar 1 file 3 Ctrl+O
shown True True True True
added 4 saveMenuItem Save
edited Open...
typing False
swapped sep open
line sep 10 True
line2 separator2 separator1
deleted 4
strip 2 editMenuItem True
context True True
toolbox-groups True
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

// The menus of a form: the nodes MenuBar, ContextMenu and MenuItem are made by the loader, shown by the editor of the menus (the strip under the title, the lists under the items), and
// changed by the text that is typed there.
class Program
{
    static FormNode Item(FormNode parent, String name)
    {
        for (Int32 i = 0; i < parent.Children.Count; i++)
            if (parent.Children[i].Name == name)
                return parent.Children[i];

        throw new Exception("no " + name);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-menus", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    MenuBar mb\n    {\n        MenuItem file (text: \"&File\")\n        {\n            MenuItem open (text: \"&Open\", shortcut: \"Ctrl+O\")\n            MenuItem sep (text: \"-\")\n            MenuItem exit (text: \"E&xit\")\n        }\n    }\n    ContextMenu ctx\n    {\n        MenuItem cut (text: \"Cut\")\n    }\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        LoadedForm loaded = view.Loaded!;
        Console.WriteLine("loaded " + loaded.Components.Count + " " + loaded.Problems.Count + " " + view.HasMenuBar + " " + (view.MenuHeight > 0 ? 2 : 0));

        MenuBar bar = (MenuBar)loaded.Components[0];
        MenuItem file = (MenuItem)loaded.Components[1];
        Console.WriteLine("bar " + bar.Items.Count + " " + file.Text.Replace("&", "").ToLower() + " " + file.Count + " " + ((MenuItem)loaded.Components[2]).Shortcut);

        FormNode form = view.File!.Forms[0];
        FormNode mbNode = Item(form, "mb");
        FormNode fileNode = Item(mbNode, "file");
        view.Select(fileNode);
        MenuEditor editor = view.Menus;
        FormNode openNode = Item(fileNode, "open");
        Console.WriteLine("shown " + (editor.BoundsOf(fileNode) != null) + " " + (editor.BoundsOf(openNode) != null) + " " + (editor.SlotOf(fileNode) != null) + " " + (editor.SlotOf(mbNode) != null));

        // a new item in the list of File
        editor.BeginNew(fileNode);
        editor.TypedText = "Save";
        editor.Commit();
        fileNode = Item(Item(view.File!.Forms[0], "mb"), "file");
        FormNode saved = fileNode.Children[fileNode.Children.Count - 1];
        Console.WriteLine("added " + fileNode.Children.Count + " " + saved.Name + " " + (document.Text.IndexOf("MenuItem saveMenuItem (text: \"Save\")") >= 0 ? "Save" : "?"));
        editor.Cancel();

        // the text of an item
        editor.BeginEdit(Item(fileNode, "open"));
        editor.TypedText = "Open...";
        editor.Commit();
        FormNode openNow = Item(Item(Item(view.File!.Forms[0], "mb"), "file"), "open");
        Console.WriteLine("edited " + document.Text.Substring(document.Text.IndexOf("Open..."), 7));
        Console.WriteLine("typing " + editor.IsTyping);

        // order
        fileNode = Item(Item(view.File!.Forms[0], "mb"), "file");
        FormNode last = fileNode.Children[fileNode.Children.Count - 1];
        view.SwapWithSibling(openNow, 1);
        fileNode = Item(Item(view.File!.Forms[0], "mb"), "file");
        Console.WriteLine("swapped " + fileNode.Children[0].Name.Replace("MenuItem", "") + " " + fileNode.Children[1].Name);

        // a line before the item
        view.Select(fileNode.Children[0]);
        editor.OnKeyDown(new KeyEvent(Key.Insert, Modifiers.None, false));
        fileNode = Item(Item(view.File!.Forms[0], "mb"), "file");
        Console.WriteLine("line " + fileNode.Children[0].Name.Substring(0, 3) + " " + fileNode.Children[0].Name.Length + " " + (fileNode.Children[0].Name == "separator1"));

        // a second line gets another name
        view.Select(fileNode.Children[0]);
        editor.OnKeyDown(new KeyEvent(Key.Insert, Modifiers.None, false));
        fileNode = Item(Item(view.File!.Forms[0], "mb"), "file");
        Console.WriteLine("line2 " + fileNode.Children[0].Name + " " + fileNode.Children[1].Name);
        view.Select(fileNode.Children[0]);
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        fileNode = Item(Item(view.File!.Forms[0], "mb"), "file");

        // Delete removes the selected item
        view.Select(fileNode.Children[0]);
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        fileNode = Item(Item(view.File!.Forms[0], "mb"), "file");
        Console.WriteLine("deleted " + fileNode.Children.Count);

        // a new menu of the strip
        mbNode = Item(view.File!.Forms[0], "mb");
        view.Select(mbNode);
        editor.BeginNew(mbNode);
        editor.TypedText = "Edit";
        editor.Commit();
        editor.Cancel();
        mbNode = Item(view.File!.Forms[0], "mb");
        Console.WriteLine("strip " + mbNode.Children.Count + " " + mbNode.Children[1].Name + " " + (editor.BoundsOf(mbNode.Children[1]) != null));

        // the context menu
        FormNode ctx = Item(view.File!.Forms[0], "ctx");
        FormNode cut = Item(ctx, "cut");
        view.Select(cut);
        Console.WriteLine("context " + (editor.BoundsOf(cut) != null) + " " + (editor.SlotOf(ctx) != null));

        ToolboxView toolbox = new ToolboxView();
        Boolean groups = false;
        for (Int32 i = 0; i < toolbox.RowCount; i++)
            if (toolbox.RowIsCategory(i) && i > 1)
                groups = true;
        Console.WriteLine("toolbox-groups " + groups);
    }
}
