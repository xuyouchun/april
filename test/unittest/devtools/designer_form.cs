/* EXPECT
errors 0 ns Demo forms 1
form MainForm : Window props 2 children 4 line 4
top Panel top props 5 children 2 line 9
text [Panel top (dock: top, height: 40, padding: 8 4, margin: 3, backColor: #336699)]
padding Number [8 4] 2 [padding: 8 4]
color Color #336699
items List 3 "Error"
anchor Names 2 [left | right]
event Changed
code Code [{= () => clicks++ =}] parent Grid line 21
bad 0 1 a control needs ( ) or { } @1:25
bad 1 1 expected a value @1:32
bad 2 1 expected ":" @1:8
bad 3 1 expected the name of a property @1:36
bad 4 1 expected "form" @1:1
loaded Settings 480x320 controls 9 root 4
top Top 40 8,4 3 51,102,153
name Your name Fill
level 3 1
check True On Left, Right
grid [* auto] [auto *] Fill 1,1
nodes True True 4
problems 1
  line 21: bogus: the control has no property 'Bogus' to write
frame System.Forms.Panel 2 1 [line 1: the type 'Nothing' is not known]
*/

import System;
import April.Ide.Designer;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using April.Ide.Designer;

// FormSyntax (the tree of a `.form` text with its places) and FormLoader (the controls of it, with reflection).
class Program
{
    static String Text =
        "// a window\n"
        +         "namespace Demo;\n"
        +         "\n"
        +         "form MainForm : Window\n"
        +         "{\n"
        +         "    title: \"Settings\"\n"
        +         "    size: 480 x 320\n"
        +         "\n"
        +         "    Panel top (dock: top, height: 40, padding: 8 4, margin: 3, backColor: #336699)\n"
        +         "    {\n"
        +         "        Label (text: \"Name:\", dock: left)\n"
        +         "        TextBox name (dock: fill, placeholder: \"Your name\")\n"
        +         "    }\n"
        +         "\n"
        +         "    ComboBox level (dock: top, items: [\"Info\" \"Warn\" \"Error\"], selected: 1)\n"
        +         "    CheckBox check (text: \"On\", checked: true, anchor: left | right, onCheckedChanged: Changed)\n"
        +         "\n"
        +         "    Grid grid (dock: fill, columns: \"auto *\", rows: \"* auto\")\n"
        +         "    {\n"
        +         "        Label (text: \"A\", gridRow: 0)\n"
        +         "        Button ok (text: \"OK\", gridRow: 1, gridColumn: 1, onClick: {= () => clicks++ =}, bogus: 1)\n"
        +         "    }\n"
        +         "}\n";

    static Void Main()
    {
        FormFile file = FormSyntax.Parse(Text);
        Console.WriteLine("errors " + file.Errors.Count + " ns " + file.Namespace + " forms " + file.Forms.Count);

        FormNode form = file.Forms[0];
        Console.WriteLine("form " + form.Name + " : " + form.TypeName + " props " + form.Properties.Count + " children " + form.Children.Count + " line " + form.Line);

        FormNode top = form.Children[0];
        Console.WriteLine("top " + top.TypeName + " " + top.Name + " props " + top.Properties.Count + " children " + top.Children.Count + " line " + top.Line);
        Console.WriteLine("text [" + file.Text.Substring(top.Start, top.AttrsEnd - top.Start) + "]");
        FormProperty pad = top.Property("padding")!;
        Console.WriteLine("padding " + pad.Value.Kind + " [" + pad.Value.Source + "] " + pad.Value.Items.Count + " [" + file.Text.Substring(pad.Start, pad.End - pad.Start) + "]");
        Console.WriteLine("color " + top.Property("backColor")!.Value.Kind + " " + top.Property("BACKCOLOR")!.Value.Source);

        FormNode level = form.Children[1];
        FormProperty items = level.Property("items")!;
        Console.WriteLine("items " + items.Value.Kind + " " + items.Value.Items.Count + " " + items.Value.Items[2].Source);

        FormNode check = form.Children[2];
        FormProperty anchor = check.Property("anchor")!;
        Console.WriteLine("anchor " + anchor.Value.Kind + " " + anchor.Value.Items.Count + " [" + anchor.Value.Source + "]");
        Console.WriteLine("event " + check.Property("onCheckedChanged")!.Value.Source);

        FormNode ok = form.Children[3].Children[1];
        Console.WriteLine("code " + ok.Property("onClick")!.Value.Kind + " [" + ok.Property("onClick")!.Value.Source + "] parent " + ok.Parent!.TypeName + " line " + ok.Line);

        // mistakes
        String[] bad = new String[] { "form A : Window { Label }", "form A : Window { Label (text: ) }", "form A Window { }", "form A : Window { Label (text: \"x\" }", "label" };
        for (Int32 i = 0; i < bad.Length; i++)
        {
            FormFile f = FormSyntax.Parse(bad[i]);
            Console.WriteLine("bad " + i + " " + f.Errors.Count + " " + (f.Errors.Count > 0 ? f.Errors[0].Message + " @" + f.Errors[0].Line + ":" + f.Errors[0].Column : ""));
        }

        // the controls
        FormLoader loader = new FormLoader();
        LoadedForm loaded = loader.Load(form);
        Console.WriteLine("loaded " + loaded.Title + " " + loaded.Width + "x" + loaded.Height + " controls " + loaded.Controls.Count + " root " + loaded.Root.Controls.Count);

        Control topControl = loaded.Named["top"];
        Console.WriteLine("top " + topControl.Dock + " " + topControl.Height + " " + topControl.Padding.Left + "," + topControl.Padding.Top + " " + topControl.Margin.Top + " " + topControl.BackColor.R + "," + topControl.BackColor.G + "," + topControl.BackColor.B);
        Console.WriteLine("name " + ((TextBox)loaded.Named["name"]).Placeholder + " " + loaded.Named["name"].Dock);

        ComboBox combo = (ComboBox)loaded.Named["level"];
        Console.WriteLine("level " + combo.Count + " " + combo.SelectedIndex);

        CheckBox box = (CheckBox)loaded.Named["check"];
        Console.WriteLine("check " + box.Checked + " " + box.Text + " " + box.Anchor);

        Grid grid = (Grid)loaded.Named["grid"];
        Console.WriteLine("grid [" + grid.Rows + "] [" + grid.Columns + "] " + grid.Dock + " " + loaded.Named["ok"].GridRow + "," + loaded.Named["ok"].GridColumn);
        Console.WriteLine("nodes " + (loaded.NodeOf(loaded.Named["ok"]) == ok) + " " + (loaded.ControlOf(top) == topControl) + " " + loaded.Root.Controls.Count);
        Console.WriteLine("problems " + loaded.Problems.Count);
        for (Int32 i = 0; i < loaded.Problems.Count; i++)
            Console.WriteLine("  " + loaded.Problems[i]);

        // a form of a control, an unknown type
        FormFile other = FormSyntax.Parse("form Frame : Panel { Label inner (text: \"in\") Nothing x () }");
        LoadedForm frame = loader.Load(other.Forms[0]);
        Console.WriteLine("frame " + System.Reflection.Type.GetType(frame.Root).FullName + " " + frame.Root.Controls.Count + " " + frame.Problems.Count + " [" + frame.Problems[0] + "]");
    }
}
