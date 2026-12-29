/* EXPECT
own Ready:0 True
shown True True True
added 2 StatusSection Ready:0|:120 0
text Ready:0|Ln 3:120
moved Ln 3:120|Ready:0
deleted 1 Ready:0
plus 2 Ready:0|:120
double statusSection1 True
item (Name) text width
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

// The parts of a status bar: the nodes StatusSection in a StatusBar are made by the loader, and edited over the bar (StatusBarEditor).
class Program
{
    static FormNode Bar(FormDesignerView view)
    {
        FormNode form = view.File!.Forms[0];
        for (Int32 i = 0; i < form.Children.Count; i++)
            if (form.Children[i].TypeName == "StatusBar")
                return form.Children[i];

        throw new Exception("no bar");
    }

    static String Parts(FormDesignerView view)
    {
        StatusBar bar = (StatusBar)view.Loaded!.ControlOf(Bar(view))!;
        String text = "";
        for (Int32 i = 0; i < bar.SectionCount; i++)
            text += (i > 0 ? "|" : "") + bar.GetSection(i) + ":" + bar.GetSectionWidth(i);

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-statusbar", "null");

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 400 x 300\n    StatusBar sb (text: \"Ready\")\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        StatusBarEditor editor = view.StatusParts;
        Console.WriteLine("own " + Parts(view) + " " + (editor.ShownBar == null));

        view.Select(Bar(view));
        Rectangle? slotN = editor.SlotBounds;
        Console.WriteLine("shown " + (editor.ShownBar != null) + " " + (editor.BoundsOf(Bar(view)) != null) + " " + (slotN != null));

        // a part is added: the text of the bar is kept as the first one
        view.AddStatusSection(Bar(view), -1);
        Console.WriteLine("added " + Bar(view).Children.Count + " " + view.Selected!.TypeName + " " + Parts(view) + " " + view.Loaded!.Problems.Count);

        // its text
        editor.OnKeyDown(new KeyEvent(Key.F2, Modifiers.None, false));
        editor.TypedText = "Ln 3";
        editor.Commit();
        Console.WriteLine("text " + Parts(view));

        // the order and Delete
        editor.OnKeyDown(new KeyEvent(Key.Left, Modifiers.Control, false));
        Console.WriteLine("moved " + Parts(view));
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        Console.WriteLine("deleted " + Bar(view).Children.Count + " " + Parts(view));

        // the mouse: the plus adds, a double click types
        view.Loaded!.Root.LayoutChildren();
        view.Select(Bar(view));
        view.Loaded!.Root.LayoutChildren();
        Rectangle? s = editor.SlotBounds;
        Rectangle slot = s.Value;
        editor.OnMouseDown(new MouseEvent(slot.X + 2, slot.Y + 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("plus " + Bar(view).Children.Count + " " + Parts(view));
        view.Loaded!.Root.LayoutChildren();
        Rectangle? p = editor.BoundsOf(Bar(view).Children[0]);
        Rectangle first = p.Value;
        editor.OnMouseDown(new MouseEvent(first.X + 2, first.Y + 2, MouseButton.Left, 2, Modifiers.None));
        Console.WriteLine("double " + view.Selected!.Name + " " + editor.IsTyping);
        editor.Cancel();

        // the properties of a part
        view.Select(Bar(view).Children[1]);
        List<PropertyItem> items = view.Properties.GetItems();
        String keys = "";
        for (Int32 i = 0; i < items.Count; i++)
            keys += items[i].Key + " ";

        Console.WriteLine("item " + keys.Trim());
    }
}
