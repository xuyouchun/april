/* EXPECT
layout top 0 h>0 True edit below True status at bottom True
edit fills True True
focus True
status ok 1
cancel 1 focus True
space 2
tab -> editor True
shift+tab -> cancel True
shift+tab x2 -> name True
enter ok 2 edit text same True
caret at end 11
ctrl+left 6
shift+end [world]
typed [hello there]
ctrl+back [hello ]
delete [ello ]
double click [ello]
paste [ello ello]
undo [ello ]
redo [ello ello]
newline [ello elloa b]
caret 17
lines [line one|line two|new|~indented] 4
shift+up [e two|new]
replaced [line one|lin|~indented]
tab typed True focus stays True
disabled 2
hidden status: edit grows True
hash 3442619670
resized 300x200 buffer 300x200 edit 284
closed True windows 0
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// A form on the null backend with the built-in font: layout, painting (a hash of the pixels), the mouse, the keys, the focus, the clipboard.
class Program
{
    static Window W;

    static Void Post(EventKind k, Int32 a, Int32 b, Int32 c, Int32 d, Modifiers m)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = m;
        Host.PostEvent(e);
    }

    static Void Key(Key key, Modifiers m)
    {
        Post(EventKind.KeyDown, (Int32)key, 0, 0, 0, m);
        Post(EventKind.KeyUp, (Int32)key, 0, 0, 0, m);
        Application.Step(0);
    }

    static Void Type(String s)
    {
        for (Int32 i = 0; i < s.Length; i++)
            Post(EventKind.Text, s[i], 0, 0, 0, Modifiers.None);

        Application.Step(0);
    }

    static Void Click(Control c, Int32 x, Int32 y, Int32 clicks)
    {
        Rectangle b = c.AbsoluteBounds;
        Post(EventKind.MouseMove, b.X + x, b.Y + y, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, b.X + x, b.Y + y, 0, clicks, Modifiers.None);
        Post(EventKind.MouseUp, b.X + x, b.Y + y, 0, 1, Modifiers.None);
        Application.Step(0);
    }

    static String Show(String s) => s.Replace("\n", "|").Replace("\t", "~");

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("controls", "null");

        W = new Window("Form", 420, 300);
        StackPanel top = new StackPanel();
        top.Dock = Dock.Top; top.Orientation = Orientation.Horizontal; top.Padding = new Thickness(8);
        top.Controls.Add(new Label("Name:"));
        TextBox name = new TextBox("hello world"); name.SetSize(180, 28); top.Controls.Add(name);
        Button ok = new Button("OK"); ok.IsDefault = true; top.Controls.Add(ok);
        Button cancel = new Button("Cancel"); top.Controls.Add(cancel);
        W.Controls.Add(top);
        TextBox edit = new TextBox("line one\nline two\n\tindented"); edit.Multiline = true; edit.Dock = Dock.Fill; edit.Margin = new Thickness(8);
        W.Controls.Add(edit);
        Label status = new Label("ready"); status.Dock = Dock.Bottom; status.Padding = new Thickness(8, 4);
        W.Controls.Add(status);
        W.AcceptButton = ok;

        Int32 okClicks = 0, cancelClicks = 0;
        ok.Click += () => { okClicks++; status.Text = "ok " + okClicks; };
        cancel.Click += () => { cancelClicks++; };

        W.Show();
        Application.Step(0);

        Rectangle eb = edit.AbsoluteBounds, sb = status.AbsoluteBounds, tb = top.AbsoluteBounds;
        Console.WriteLine("layout top " + tb.Y + " h>0 " + (tb.Height > 0) + " edit below " + (eb.Y >= tb.Bottom) + " status at bottom " + (sb.Bottom == W.Height));
        Console.WriteLine("edit fills " + (eb.Width == W.Width - 16) + " " + (eb.Bottom + 8 == sb.Y));
        Console.WriteLine("focus " + (W.FocusedControl == name));

        // the mouse and the buttons
        Click(ok, 5, 5, 1);
        Console.WriteLine("status " + status.Text);
        Click(cancel, 5, 5, 1);
        Console.WriteLine("cancel " + cancelClicks + " focus " + (W.FocusedControl == cancel));
        Key(Platform.Key.Space, Modifiers.None);
        Console.WriteLine("space " + cancelClicks);

        // Tab moves the focus (name, OK, Cancel, the editor); Enter presses the default button when the control does not use it
        Key(Platform.Key.Tab, Modifiers.None);
        Console.WriteLine("tab -> editor " + (W.FocusedControl == edit));
        Key(Platform.Key.Tab, Modifiers.Shift);
        Console.WriteLine("shift+tab -> cancel " + (W.FocusedControl == cancel));
        Key(Platform.Key.Tab, Modifiers.Shift);
        Key(Platform.Key.Tab, Modifiers.Shift);
        Console.WriteLine("shift+tab x2 -> name " + (W.FocusedControl == name));
        Key(Platform.Key.Enter, Modifiers.None);
        Console.WriteLine("enter " + status.Text + " edit text same " + (edit.Text.StartsWith("line one")));

        // the single line box
        Click(name, 170, 5, 1);
        Console.WriteLine("caret at end " + name.CaretPosition);
        Key(Platform.Key.Left, Modifiers.Control);
        Console.WriteLine("ctrl+left " + name.CaretPosition);
        Key(Platform.Key.End, Modifiers.Shift);
        Console.WriteLine("shift+end [" + name.SelectedText + "]");
        Type("there");
        Console.WriteLine("typed [" + name.Text + "]");
        Key(Platform.Key.Back, Modifiers.Control);
        Console.WriteLine("ctrl+back [" + name.Text + "]");
        Key(Platform.Key.Home, Modifiers.None);
        Key(Platform.Key.Delete, Modifiers.None);
        Console.WriteLine("delete [" + name.Text + "]");
        Click(name, 8, 5, 2);
        Console.WriteLine("double click [" + name.SelectedText + "]");

        // the clipboard
        Key(Platform.Key.C, Modifiers.Control);
        Key(Platform.Key.End, Modifiers.None);
        Key(Platform.Key.V, Modifiers.Control);
        Console.WriteLine("paste [" + name.Text + "]");
        Key(Platform.Key.Z, Modifiers.Control);
        Console.WriteLine("undo [" + name.Text + "]");
        Key(Platform.Key.Y, Modifiers.Control);
        Console.WriteLine("redo [" + name.Text + "]");

        // enter does not add a line to a single line box
        Type("a\nb");
        Console.WriteLine("newline [" + name.Text + "]");

        // the many lines box
        Click(edit, 30, 10, 1);
        Key(Platform.Key.Home, Modifiers.Control);
        Key(Platform.Key.Down, Modifiers.None);
        Key(Platform.Key.End, Modifiers.None);
        Console.WriteLine("caret " + edit.CaretPosition);
        Key(Platform.Key.Enter, Modifiers.None);
        Type("new");
        Console.WriteLine("lines [" + Show(edit.Text) + "] " + edit.Buffer.LineCount);
        Key(Platform.Key.Up, Modifiers.Shift);
        Console.WriteLine("shift+up [" + Show(edit.SelectedText) + "]");
        Key(Platform.Key.Back, Modifiers.None);
        Console.WriteLine("replaced [" + Show(edit.Text) + "]");
        Key(Platform.Key.Tab, Modifiers.None);
        Console.WriteLine("tab typed " + (edit.Text.IndexOf('\t') >= 0) + " focus stays " + (W.FocusedControl == edit));

        // a disabled control does not take the input
        cancel.Enabled = false;
        Click(cancel, 5, 5, 1);
        Console.WriteLine("disabled " + cancelClicks);

        // visibility
        status.Visible = false;
        Application.Step(0);
        Console.WriteLine("hidden status: edit grows " + (edit.AbsoluteBounds.Bottom + 8 == W.Height));
        status.Visible = true;
        cancel.Enabled = true;
        W.SetFocus(null);
        Application.Step(0);
        Console.WriteLine("hash " + W.BackBuffer.Checksum());

        // a resize of the window
        W.SetClientSize(300, 200);
        Application.Step(0);
        Console.WriteLine("resized " + W.Width + "x" + W.Height + " buffer " + W.BackBuffer.Width + "x" + W.BackBuffer.Height + " edit " + edit.Width);

        W.Close();
        Console.WriteLine("closed " + W.IsClosed + " windows " + Application.WindowCount);
        Application.Shutdown();
    }
}
