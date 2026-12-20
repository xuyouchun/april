/* EXPECT
short v False h False scrollY 0 scrollX 0 vbar 0
tall v True h False scrollY 0 scrollX 0 vbar 0
wheel moved True bar follows True
bar set 100
ctrl+end at bottom True True
ctrl+home 0
wide v False h True scrollY 0 scrollX 0 vbar 0
hbar set 50
short again v False h False scrollY 0 scrollX 0 vbar 0
menu open True selection kept 10
menu closed True clipboard [hello menu]
escape closes True
select all by click 7 closed True
no buttons -1 selected 0
title click -1 selected 0
x click 0
middle click 1
closed True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The scroll bars of a text box of many lines, and the x of the tabs.
class Box : TextBox
{
    public int SY => ScrollY;
    public int SX => ScrollX;
}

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

    static Void ClickAt(Int32 x, Int32 y, Int32 clicks)
    {
        Post(EventKind.MouseMove, x, y, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, x, y, 0, clicks, Modifiers.None);
        Post(EventKind.MouseUp, x, y, 0, 1, Modifiers.None);
        Application.Step(0);
    }

    static Void Click(Control c, Int32 x, Int32 y, Int32 clicks)
    {
        Rectangle b = c.AbsoluteBounds;
        ClickAt(b.X + x, b.Y + y, clicks);
    }

    static Void Wheel(Control c, Int32 x, Int32 y, Int32 notches)
    {
        Rectangle b = c.AbsoluteBounds;
        Post(EventKind.MouseMove, b.X + x, b.Y + y, 0, 0, Modifiers.None);
        Post(EventKind.MouseWheel, b.X + x, b.Y + y, 0, notches * 120, Modifiers.None);
        Application.Step(0);
    }

    static ScrollBar BarOf(Control c, Int32 index) => (ScrollBar)c.Controls[index];

    static Void Report(String name, Box box)
    {
        ScrollBar v = BarOf(box, 0), h = BarOf(box, 1);
        Console.WriteLine(name + " v " + v.Visible + " h " + h.Visible + " scrollY " + box.SY + " scrollX " + box.SX + " vbar " + v.Value);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("controls3", "null");

        W = new Window("Form3", 640, 400);

        Box box = new Box();
        box.Multiline = true;
        box.SetBounds(0, 0, 300, 120);
        W.Controls.Add(box);
        Application.Step(0);

        box.Text = "short";
        Report("short", box);

        String lines = "";
        for (Int32 i = 0; i < 60; i++)
            lines += "line " + i + "\n";
        box.Text = lines;
        Report("tall", box);

        Wheel(box, 50, 50, -3);
        Console.WriteLine("wheel moved " + (box.SY > 0) + " bar follows " + (BarOf(box, 0).Value == box.SY));

        BarOf(box, 0).Value = 100;
        Console.WriteLine("bar set " + box.SY);

        box.Focus();
        Key(Key.End, Modifiers.Control);
        ScrollBar vb = BarOf(box, 0);
        Console.WriteLine("ctrl+end at bottom " + (box.SY == vb.MaxValue) + " " + (box.SY > 0));
        Key(Key.Home, Modifiers.Control);
        Console.WriteLine("ctrl+home " + box.SY);

        box.Text = "x" + "".PadRight(200, 'a');
        Report("wide", box);

        BarOf(box, 1).Value = 50;
        Console.WriteLine("hbar set " + box.SX);

        box.Text = "short again";
        Report("short again", box);

        // the menu of the right button
        box.Text = "hello menu";
        box.Focus();
        box.SelectAll();
        Rectangle bb = box.AbsoluteBounds;
        Post(EventKind.MouseMove, bb.X + 40, bb.Y + 30, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, bb.X + 40, bb.Y + 30, 1, 1, Modifiers.None);
        Post(EventKind.MouseUp, bb.X + 40, bb.Y + 30, 1, 1, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("menu open " + W.HasPopup + " selection kept " + box.SelectionLength);

        Key(Key.Down, Modifiers.None);
        Key(Key.Down, Modifiers.None);
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("menu closed " + !W.HasPopup + " clipboard [" + Host.GetClipboardText() + "]");

        Post(EventKind.MouseDown, bb.X + 40, bb.Y + 30, 1, 1, Modifiers.None);
        Post(EventKind.MouseUp, bb.X + 40, bb.Y + 30, 1, 1, Modifiers.None);
        Application.Step(0);
        Key(Key.Escape, Modifiers.None);
        Console.WriteLine("escape closes " + !W.HasPopup);

        // a click on an item: Select All is the last one
        box.Text = "abc def";
        Post(EventKind.MouseDown, bb.X + 40, bb.Y + 30, 1, 1, Modifiers.None);
        Post(EventKind.MouseUp, bb.X + 40, bb.Y + 30, 1, 1, Modifiers.None);
        Application.Step(0);
        Int32 ih = box.Font.Height + 2 * box.Theme.Px(4);
        Int32 sep = box.Theme.Px(7);
        Int32 y = bb.Y + 30 + 1 + 5 * ih + 2 * sep + ih / 2;
        ClickAt(bb.X + 50, y, 1);
        Console.WriteLine("select all by click " + box.SelectionLength + " closed " + !W.HasPopup);

        // the x of the tabs
        TabControl tabs = new TabControl();
        tabs.SetBounds(0, 150, 400, 100);
        tabs.AddPage(new TabPage("alpha"));
        tabs.AddPage(new TabPage("beta"));
        tabs.AddPage(new TabPage("gamma"));
        W.Controls.Add(tabs);
        Application.Step(0);

        Int32 requested = -1;
        tabs.TabCloseRequested += (i) => { requested = i; };

        Int32 h = tabs.StripHeight;
        Int32 w0 = tabs.Font.MeasureWidth("alpha") + 2 * tabs.Theme.Px(14);
        Click(tabs, 10, h / 2, 1);
        Console.WriteLine("no buttons " + requested + " selected " + tabs.SelectedIndex);

        tabs.ShowCloseButtons = true;
        Application.Step(0);
        Click(tabs, 10, h / 2, 1);
        Console.WriteLine("title click " + requested + " selected " + tabs.SelectedIndex);

        Int32 tab0 = w0 + tabs.Theme.Px(14) + tabs.Theme.Px(4);
        Click(tabs, tab0 - tabs.Theme.Px(8) - tabs.Theme.Px(7), h / 2, 1);
        Console.WriteLine("x click " + requested);

        requested = -1;
        Int32 tab1x = tab0 + 5;
        Post(EventKind.MouseMove, tabs.AbsoluteBounds.X + tab1x, tabs.AbsoluteBounds.Y + h / 2, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, tabs.AbsoluteBounds.X + tab1x, tabs.AbsoluteBounds.Y + h / 2, 2, 1, Modifiers.None);
        Post(EventKind.MouseUp, tabs.AbsoluteBounds.X + tab1x, tabs.AbsoluteBounds.Y + h / 2, 2, 1, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("middle click " + requested);

        W.Close();
        Application.Step(0);
        Console.WriteLine("closed " + W.IsClosed);
    }
}
