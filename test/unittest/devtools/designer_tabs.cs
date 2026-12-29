/* EXPECT
loaded 0 One|Two 0 True
shown One|Two 1 True True True
inside One|Two 0
added 3 tabPage1 One|Two|Page 2 0
title One|Two|Three 2
moved One|Three|Two 1
deleted One|Two 0
plus 3
put 1 Label
move False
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

// The pages of a tab control: the nodes TabPage are made by the loader, the tab of the selected page is the shown one, and the pages are edited on the tabs (TabEditor).
class Program
{
    static FormNode Tabs(FormDesignerView view) => view.File!.Forms[0].Children[0];

    static TabControl Control(FormDesignerView view) => (TabControl)view.Loaded!.ControlOf(Tabs(view))!;

    static String Titles(FormDesignerView view)
    {
        TabControl tabs = Control(view);
        String text = "";
        for (Int32 i = 0; i < tabs.PageCount; i++)
            text += (i > 0 ? "|" : "") + tabs.GetPage(i).Text;

        return text + " " + tabs.SelectedIndex;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-tabs", "null");

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 400 x 300\n    TabControl tc (x: 10, y: 10, width: 300, height: 200)\n    {\n        TabPage one (text: \"One\")\n        {\n            Button b1 (text: \"A\", x: 5, y: 5, width: 60, height: 24)\n        }\n        TabPage two (text: \"Two\")\n    }\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        TabEditor editor = view.Tabs;
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + Titles(view) + " " + (editor.ShownTabs == null));

        // the page that is selected is the one that is shown
        view.Select(Tabs(view).Children[1]);
        Console.WriteLine("shown " + Titles(view) + " " + (editor.ShownTabs != null) + " " + (editor.BoundsOf(Tabs(view).Children[0]) != null) + " " + (editor.SlotBounds != null));
        view.Select(Tabs(view).Children[0].Children[0]);
        Console.WriteLine("inside " + Titles(view));

        // a page is added
        view.Select(Tabs(view));
        view.AddTabPage(Tabs(view), -1);
        Console.WriteLine("added " + Tabs(view).Children.Count + " " + view.Selected!.Name + " " + Titles(view) + " " + view.Loaded!.Problems.Count);

        // its title
        editor.OnKeyDown(new KeyEvent(Key.F2, Modifiers.None, false));
        editor.TypedText = "Three";
        editor.Commit();
        Console.WriteLine("title " + Titles(view));

        // the order, the keys, Delete
        editor.OnKeyDown(new KeyEvent(Key.Left, Modifiers.Control, false));
        Console.WriteLine("moved " + Titles(view));
        editor.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        Console.WriteLine("deleted " + Titles(view));

        // the plus, with the mouse
        view.Select(Tabs(view));
        view.Loaded!.Root.LayoutChildren();
        Rectangle? s = editor.SlotBounds;
        Rectangle slot = s.Value;
        editor.OnMouseDown(new MouseEvent(slot.X + 2, slot.Y + 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("plus " + Tabs(view).Children.Count);

        // a control put in the tab control goes to its page
        view.Select(Tabs(view).Children[1]);
        view.AddToSelection("Label");
        Console.WriteLine("put " + Tabs(view).Children[1].Children.Count + " " + Tabs(view).Children[1].Children[0].TypeName);

        // a page is not moved by the mouse
        Console.WriteLine("move " + view.CanMove(Tabs(view).Children[0]));
    }
}
