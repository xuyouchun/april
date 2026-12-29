/* EXPECT
loaded 0 (###) ###-#### False
typed (555) ___-____ 4 [555]
full (555) 123-4567 True 5551234567
back (55_) 123-4567 3 False
delete (55_) 123-4567 3
replace (9__) ___-____
set (123) 456-7890 1234567890
raw (42_) ___-____
code ab-12_ True ab12
optional ab-12z
toolbox True True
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

// MaskedTextBox: the places of the mask take the characters that fit, the fixed ones are jumped over; the loader reads `mask` and `promptChar`.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-masked", "null");
        ToolboxCatalog.RegisterDefaults();

        Document document = Document.CreateUntitled(1);
        document.Buffer.Replace(0, 0, "form F : Window\n{\n    size: 400 x 300\n    MaskedTextBox phone (x: 10, y: 10, width: 140, height: 26, mask: \"(000) 000-0000\", promptChar: \"#\")\n}\n");
        FormDesignerView view = new FormDesignerView(document);
        view.SetBounds(0, 0, 900, 700);
        view.LayoutChildren();
        MaskedTextBox box = (MaskedTextBox)view.Loaded!.ControlOf(view.File!.Forms[0].Children[0])!;
        Console.WriteLine("loaded " + view.Loaded!.Problems.Count + " " + box.Text + " " + box.MaskCompleted);

        box.PromptChar = "_";
        box.OnTextInput("5");
        box.OnTextInput("x");
        box.OnTextInput("55");
        Console.WriteLine("typed " + box.Text + " " + box.CaretPosition + " [" + box.Value + "]");
        box.InsertText("1234567");
        Console.WriteLine("full " + box.Text + " " + box.MaskCompleted + " " + box.Value);

        // Backspace jumps back over the fixed characters; Delete clears the place at the caret
        box.CaretPosition = 6;
        box.OnKeyDown(new KeyEvent(Key.Back, Modifiers.None, false));
        Console.WriteLine("back " + box.Text + " " + box.CaretPosition + " " + box.MaskCompleted);
        box.OnKeyDown(new KeyEvent(Key.Delete, Modifiers.None, false));
        Console.WriteLine("delete " + box.Text + " " + box.CaretPosition);

        // a selection is replaced
        box.Select(0, box.Text.Length);
        box.OnTextInput("9");
        Console.WriteLine("replace " + box.Text);

        // the text that is set
        box.Text = "(123) 456-7890";
        Console.WriteLine("set " + box.Text + " " + box.Value);
        box.Text = "42";
        Console.WriteLine("raw " + box.Text);

        // letters and optional places
        MaskedTextBox code = new MaskedTextBox();
        code.Mask = "LL-00?";
        code.OnTextInput("ab12");
        Console.WriteLine("code " + code.Text + " " + code.MaskCompleted + " " + code.Value);
        code.OnTextInput("z");
        Console.WriteLine("optional " + code.Text);

        Boolean found = false;
        for (Int32 i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (ToolboxCatalog.Entries[i].TypeName == "MaskedTextBox")
                found = ToolboxCatalog.Entries[i].Category == ToolboxCatalog.CommonControls;

        Console.WriteLine("toolbox " + found + " " + (FormEvents.For("MaskedTextBox", false).IndexOf("MaskCompletedChanged") >= 0));
    }
}
