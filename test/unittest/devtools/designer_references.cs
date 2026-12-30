/* EXPECT
choices (none)|ctx|menu2
select-ctx ctx
clear-one False True
delete-menu False
undo True
clear-both False False
none-choice False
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

// A property that names a component of the form (contextMenu, imageList, dataSource) is chosen from the ones that the form has; it goes when the component is deleted.
class Program
{
    static PropertyItem? Find(List<PropertyItem> items, String key)
    {
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == key)
                return items[i];

        return null;
    }

    static String Join(List<String> list)
    {
        String s = "";
        for (Int32 i = 0; i < list.Count; i++)
            s += (i > 0 ? "|" : "") + list[i];

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-references", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    ContextMenu ctx ()\n    ContextMenu menu2 ()\n    Button ok (text: \"OK\", x: 10, y: 10, width: 80, height: 26, contextMenu: ctx)\n    Button cancel (text: \"No\", x: 10, y: 50, width: 80, height: 26, contextMenu: menu2)\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        FormNode form = view.File!.Forms[0];

        view.Select(form.Children[2]);
        List<PropertyItem> items = view.Properties.GetItems();
        PropertyItem item = Find(items, "contextMenu")!;
        Console.WriteLine("choices " + Join(item.Choices));
        Console.WriteLine("select-ctx " + item.Value);

        // deleting the menu takes the property of the button that named it (the other one stays)
        view.Select(form.Children[0]);
        view.DeleteNode(form.Children[0]);
        form = view.File!.Forms[0];
        Console.WriteLine("clear-one " + (document.Text.IndexOf("contextMenu: ctx") >= 0) + " " + (document.Text.IndexOf("contextMenu: menu2") >= 0));
        Console.WriteLine("delete-menu " + (document.Text.IndexOf("ContextMenu ctx") >= 0));

        // the deletion is one step of the undo: the menu and the property are back
        document.Buffer.Undo();
        Console.WriteLine("undo " + (document.Text.IndexOf("contextMenu: ctx") >= 0 && document.Text.IndexOf("ContextMenu ctx") >= 0));

        // both menus at once
        form = view.File!.Forms[0];
        List<FormNode> both = new List<FormNode>();
        both.Add(form.Children[0]);
        both.Add(form.Children[1]);
        view.SelectMany(both);
        view.DeleteSelected();
        Console.WriteLine("clear-both " + (document.Text.IndexOf("contextMenu") >= 0) + " " + (document.Text.IndexOf("ContextMenu") >= 0));

        // the choice (none) takes the property away
        document.Buffer.Undo();
        form = view.File!.Forms[0];
        view.Select(form.Children[2]);
        items = view.Properties.GetItems();
        view.Properties.Set(Find(items, "contextMenu")!, "(none)");
        Console.WriteLine("none-choice " + (document.Text.IndexOf("contextMenu: ctx") >= 0));
    }
}
