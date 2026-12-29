/* EXPECT
plain ...........
format rrrrr......
selection rrrrr.bbbbb True
insert >>Hello world ..rrrrr.bbbbb
delete >>Helworld ..rrrbbbbb
typed ..rrrbbbbbb
typing-style ..rrrbbbbbbb True False
log ok|error|done| ...rrrrrr.....
reset ...
drawn True
loaded 0 abc True True
toolbox True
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

// RichTextBox: the styles of the characters follow the edits; the loader makes the control; the drawing does not fail with styles.
class Program
{
    // the flags of the characters as a text: r (color), b (bold), u (underline), s (strikeout), . (plain)
    static String Flags(RichTextBox box)
    {
        String text = "";
        for (Int32 i = 0; i < box.Text.Length; i++)
        {
            TextStyle s = box.GetStyle(i);
            String f = (s.HasFore ? "r" : "") + (s.Bold ? "b" : "") + (s.Underline ? "u" : "") + (s.Strikeout ? "s" : "");
            text += f.Length == 0 ? "." : f.Substring(0, 1);
        }

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-rich", "null");
        ToolboxCatalog.RegisterDefaults();

        RichTextBox box = new RichTextBox();
        box.SetBounds(0, 0, 300, 100);
        box.Text = "Hello world";
        Console.WriteLine("plain " + Flags(box));
        box.Format(0, 5, Color.FromArgb(255, 0, 0), Color.FromArgb(0, 0, 0, 0), false, false, false);
        Console.WriteLine("format " + Flags(box));

        // the selection
        box.Select(6, 5);
        box.SelectionBold = true;
        box.SelectionUnderline = true;
        Console.WriteLine("selection " + Flags(box) + " " + box.SelectionBold);

        // an edit moves the styles: text before the red part, text after the end, a part that is deleted
        box.Select(0, 0);
        box.InsertText(">>");
        Console.WriteLine("insert " + box.Text + " " + Flags(box));
        box.Select(5, 3);
        box.InsertText("");
        Console.WriteLine("delete " + box.Text + " " + Flags(box));

        // what is typed has the style of the character before; a style chosen with no selection is for the next characters
        box.Select(box.Text.Length, 0);
        box.InsertText("!");
        Console.WriteLine("typed " + Flags(box));
        box.SelectionStrikeout = true;
        box.InsertText("?");
        Console.WriteLine("typing-style " + Flags(box) + " " + box.GetStyle(box.Text.Length - 1).Strikeout + " " + box.GetStyle(box.Text.Length - 2).Strikeout);

        // a log
        RichTextBox log = new RichTextBox();
        log.SetBounds(0, 0, 300, 100);
        log.AppendText("ok\n");
        log.AppendText("error\n", Color.FromArgb(255, 0, 0));
        log.AppendText("done\n");
        Console.WriteLine("log " + log.Text.Replace("\n", "|") + " " + Flags(log).Replace("\n", "_"));

        // the text that is set takes the styles away
        box.Text = "new";
        Console.WriteLine("reset " + Flags(box));

        // it is drawn
        box.Format(0, 2, Color.FromArgb(0, 0, 255), Color.FromArgb(255, 255, 0), true, true, true);
        Bitmap bitmap = new Bitmap(300, 100);
        Graphics g = new Graphics(bitmap);
        box.OnPaint(g);
        Console.WriteLine("drawn " + (bitmap.Width == 300));

        // the loader
        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 400 x 300\n    RichTextBox rt (x: 10, y: 10, width: 200, height: 100, text: \"abc\", readOnly: true)\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        RichTextBox loaded = (RichTextBox)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0])!;
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + loaded.Text + " " + loaded.ReadOnly + " " + loaded.Multiline);

        Boolean found = false;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (ToolboxCatalog.Entries[i].TypeName == "RichTextBox")
                found = ToolboxCatalog.Entries[i].Category == ToolboxCatalog.CommonControls;

        Console.WriteLine("toolbox " + found);
    }
}
