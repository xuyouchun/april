/* EXPECT
progress 0.25
progress clamp 100
track 3 raised 1
track right 4
track end 10
track mouse left 0
numeric 7 [7]
numeric clamp 100
numeric places [1.5]
numeric up 13
numeric down 11
numeric key 12
group 22 [Box]
link 1
list 3 2 [b] changed 1 activated 1 width 300 cell [1]
list bad index -1
calendar 2026-2 [2026-02-03]
calendar prev 2025-12
calendar right 2026-02-04
calendar page 2026-03-04
calendar day-at 2026-03-01
picker [2026-05-07] changed 1 dropped False
picker month [2026-04-07]
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// ProgressBar, TrackBar, NumericUpDown, GroupBox, LinkLabel, ListView, MonthCalendar and DateTimePicker: the values, the keys and the mouse (without a window).
class Program
{
    static MouseEvent Down(Int32 x, Int32 y, Int32 clicks) => new MouseEvent(x, y, MouseButton.Left, clicks, Modifiers.None);
    static KeyEvent Key_(Key k) => new KeyEvent(k, Modifiers.None, false);

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("controls5", "null");

        ProgressBar bar = new ProgressBar();
        bar.Value = 25;
        Console.WriteLine("progress " + bar.Fraction);
        bar.Value = 500;
        Console.WriteLine("progress clamp " + bar.Value);

        TrackBar track = new TrackBar();
        track.SetBounds(0, 0, 116, 28);
        Int32 raised = 0;
        track.ValueChanged += () => { raised++; };
        track.Value = 3;
        track.Value = 3;
        Console.WriteLine("track " + track.Value + " raised " + raised);
        track.OnKeyDown(Key_(Key.Right));
        Console.WriteLine("track right " + track.Value);
        track.OnKeyDown(Key_(Key.End));
        Console.WriteLine("track end " + track.Value);
        track.OnMouseDown(Down(8, 14, 1));
        Console.WriteLine("track mouse left " + track.Value);

        NumericUpDown num = new NumericUpDown();
        num.SetBounds(0, 0, 100, 24);
        num.LayoutChildren();
        num.Value = 7;
        Console.WriteLine("numeric " + num.Value + " [" + num.FieldText + "]");
        num.Value = 500;
        Console.WriteLine("numeric clamp " + num.Value);
        num.DecimalPlaces = 1;
        num.Value = 1.5;
        Console.WriteLine("numeric places [" + num.FieldText + "]");
        num.DecimalPlaces = 0;
        num.Value = 12;
        num.OnMouseDown(Down(95, 3, 1));
        Console.WriteLine("numeric up " + num.Value);
        num.OnMouseDown(Down(95, 20, 1));
        num.OnMouseDown(Down(95, 20, 1));
        Console.WriteLine("numeric down " + num.Value);
        num.OnKeyDown(Key_(Key.Up));
        Console.WriteLine("numeric key " + num.Value);

        GroupBox group = new GroupBox("Box");
        Console.WriteLine("group " + group.Padding.Top + " [" + group.Text + "]");

        LinkLabel link = new LinkLabel("go");
        link.SetBounds(0, 0, 40, 20);
        Int32 clicks = 0;
        link.Click += () => { clicks++; };
        link.OnMouseUp(Down(5, 5, 1));
        Console.WriteLine("link " + clicks);

        ListView list = new ListView();
        list.SetBounds(0, 0, 300, 150);
        list.LayoutChildren();
        list.AddColumn("Name", 150);
        list.AddColumn("Size", 150);
        list.AddItem("a", "1");
        list.AddItem("b", "2");
        list.AddItem("c", "3");
        Int32 changed = 0, activated = 0;
        list.SelectionChanged += () => { changed++; };
        list.ItemActivated += () => { activated++; };
        list.SelectedIndex = 1;
        list.SelectedIndex = 1;
        list.Activate();
        Console.WriteLine("list " + list.Items.Count + " " + list.Columns.Count + " [" + list.SelectedItem!.Text + "] changed " + changed + " activated " + activated + " width " + list.ColumnsWidth + " cell [" + list.Items[0].Cell(1) + "]");
        list.SelectedIndex = 9;
        Console.WriteLine("list bad index " + list.SelectedIndex);

        MonthCalendar cal = new MonthCalendar();
        cal.SetBounds(0, 0, 224, 200);
        cal.Value = new DateTime(2026, 2, 3);
        Console.WriteLine("calendar " + cal.ShownYear + "-" + cal.ShownMonth + " [" + DateTimePicker.Format(cal.Value) + "]");
        cal.ShowMonth(2026, 0);
        Console.WriteLine("calendar prev " + cal.ShownYear + "-" + cal.ShownMonth);
        cal.Value = new DateTime(2026, 2, 3);
        cal.OnKeyDown(Key_(Key.Right));
        Console.WriteLine("calendar right " + DateTimePicker.Format(cal.Value));
        cal.OnKeyDown(Key_(Key.PageDown));
        Console.WriteLine("calendar page " + DateTimePicker.Format(cal.Value));
        Int32 hh = 28;
        DateTime? day = cal.DayAt(1, hh + 28);
        Console.WriteLine("calendar day-at " + (day == null ? "none" : DateTimePicker.Format(day.Value)));

        DateTimePicker picker = new DateTimePicker();
        picker.Value = new DateTime(2026, 5, 6);
        Int32 pc = 0;
        picker.ValueChanged += () => { pc++; };
        picker.OnKeyDown(Key_(Key.Up));
        Console.WriteLine("picker [" + picker.ValueText + "] changed " + pc + " dropped " + picker.IsDroppedDown);
        picker.OnKeyDown(Key_(Key.PageDown));
        Console.WriteLine("picker month [" + picker.ValueText + "]");
    }
}
