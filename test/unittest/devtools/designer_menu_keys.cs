/* EXPECT
down-into a
down b
down-slot True
up-commit False cMenuItem 3
right-new True
esc False 3
enter True
box-down False b True
left a
esc1 a
esc2 file
esc3 mb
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

// The keys of the menu editor: Right goes into the list of the item (a new item is typed when it has none), Left closes it, Up and Down move over the items and over the place
// of a new one; in the text Enter ends it, Esc cancels it, Up and Down end it and move.
class Program
{
    static FormNode Item(FormNode parent, String name)
    {
        for (Int32 i = 0; i < parent.Children.Count; i++)
            if (parent.Children[i].Name == name)
                return parent.Children[i];

        throw new Exception("no " + name);
    }

    static void Press(MenuEditor editor, Key k)
    {
        editor.OnKeyDown(new KeyEvent(k, Modifiers.None, false));
    }

    static void PressBox(MenuEditor editor, Key k)
    {
        editor.Box.OnKeyDown(new KeyEvent(k, Modifiers.None, false));
    }

    static String Sel(FormDesignerView view)
    {
        return view.Selected == null ? "-" : view.Selected.Name;
    }

    static FormNode File(FormDesignerView view)
    {
        return Item(Item(view.File!.Forms[0], "mb"), "file");
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-menu-keys", "null");

        String text = "form F : Window\n{\n    size: 400 x 300\n    MenuBar mb\n    {\n        MenuItem file (text: \"File\")\n        {\n            MenuItem a (text: \"A\")\n            MenuItem b (text: \"B\")\n        }\n    }\n}\n";
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, text);
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        MenuEditor editor = view.Menus;

        view.Select(File(view));
        Press(editor, Key.Down);
        Console.WriteLine("down-into " + Sel(view));
        Press(editor, Key.Down);
        Console.WriteLine("down " + Sel(view));
        Press(editor, Key.Down);
        Console.WriteLine("down-slot " + editor.IsTyping);
        editor.TypedText = "C";
        PressBox(editor, Key.Up);
        Console.WriteLine("up-commit " + editor.IsTyping + " " + Sel(view) + " " + File(view).Children.Count);

        // Right on an item without items: its list, to type
        Press(editor, Key.Right);
        Console.WriteLine("right-new " + editor.IsTyping);
        editor.TypedText = "D";
        PressBox(editor, Key.Escape);
        Console.WriteLine("esc " + editor.IsTyping + " " + File(view).Children.Count);
        editor.Cancel();

        // Enter on an item: its text; Down in the text ends it and goes on
        view.Select(Item(File(view), "a"));
        Press(editor, Key.Enter);
        Console.WriteLine("enter " + editor.IsTyping);
        editor.TypedText = "A2";
        editor.Box.OnKeyDown(new KeyEvent(Key.Down, Modifiers.None, false));
        Console.WriteLine("box-down " + editor.IsTyping + " " + Sel(view) + " " + (document.Text.IndexOf("A2") >= 0));

        // Left closes the list
        view.Select(Item(File(view), "a"));
        Press(editor, Key.Right);
        editor.TypedText = "x";
        editor.Commit();
        view.Select(Item(File(view), "a").Children[0]);
        Press(editor, Key.Left);
        Console.WriteLine("left " + Sel(view));

        // Esc outside the text: back to the item that has the list, from the strip the menu closes
        view.Select(Item(File(view), "a").Children[0]);
        Press(editor, Key.Escape);
        Console.WriteLine("esc1 " + Sel(view));
        Press(editor, Key.Escape);
        Console.WriteLine("esc2 " + Sel(view));
        Press(editor, Key.Escape);
        Console.WriteLine("esc3 " + Sel(view));
    }
}
