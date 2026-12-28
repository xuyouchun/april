/*
 *  System.Forms.dll
 *
 *  MonthCalendar: a month of days to choose one from (the arrows at the top go to the other months; the keys move by a day or a week). DateTimePicker: a field with a date
 *  (yyyy-MM-dd) and a button that drops a MonthCalendar down; Up and Down add and take away a day. ValueChanged is raised when the date changes.
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class MonthCalendar : Control
{
    public override IconKind DefaultIcon => IconKind.CtlMonthCalendar;

    private DateTime __value = DateTime.Today;
    private int __year, __month;

    public event Action ValueChanged;

    public static readonly string[] MonthNames = new string[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
    public static readonly string[] DayNames = new string[] { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };

    public MonthCalendar()
    {
        Focusable = true;
        __year = __value.Year;
        __month = __value.Month;
    }

    [Property("The current value.", Category = "Behavior")]
    public DateTime Value
    {
        get => __value;
        set
        {
            DateTime v = value.Date;
            __year = v.Year;
            __month = v.Month;
            if (v == __value)
            {
                Invalidate();
                return;
            }

            __value = v;
            Invalidate();
            if (ValueChanged != null)
                ValueChanged();
        }
    }

    // The month that is shown.
    public int ShownYear => __year;
    public int ShownMonth => __month;

    public void ShowMonth(int year, int month)
    {
        while (month < 1) { month += 12; year--; }
        while (month > 12) { month -= 12; year++; }
        __year = Math.Max(1, Math.Min(9998, year));
        __month = month;
        Invalidate();
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(224), Theme.Px(200));

    private int HeaderH => Theme.Px(28);
    private int RowH => Math.Max(1, (Height - HeaderH) / 7);
    private int CellW => Math.Max(1, Width / 7);

    // The first day that is shown (the Sunday on or before the first of the month).
    private DateTime FirstShown()
    {
        DateTime first = new DateTime(__year, __month, 1);
        return first.AddDays(-(int)first.DayOfWeek);
    }

    // The day at the point of the control; null when it is not on a day.
    public DateTime? DayAt(int x, int y)
    {
        int row = (y - HeaderH) / RowH - 1;
        int col = x / CellW;
        if (y < HeaderH + RowH || row < 0 || row > 5 || col < 0 || col > 6)
            return null;

        return FirstShown().AddDays(row * 7 + col);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        if (e.Y < HeaderH)
        {
            if (e.X < CellW * 1.5)
                ShowMonth(__year, __month - 1);
            else if (e.X > Width - CellW * 1.5)
                ShowMonth(__year, __month + 1);

            return;
        }

        DateTime? day = DayAt(e.X, e.Y);
        if (day != null)
            Value = day.Value;
    }

    public override void OnKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case Key.Left: Value = __value.AddDays(-1); e.Handled = true; break;
            case Key.Right: Value = __value.AddDays(1); e.Handled = true; break;
            case Key.Up: Value = __value.AddDays(-7); e.Handled = true; break;
            case Key.Down: Value = __value.AddDays(7); e.Handled = true; break;
            case Key.PageUp: Value = __value.AddMonths(-1); e.Handled = true; break;
            case Key.PageDown: Value = __value.AddMonths(1); e.Handled = true; break;
        }
    }

    private void Centered(Graphics g, string text, Color color, int x, int y, int w, int h)
    {
        Font f = Font;
        g.DrawString(text, f, color, x + (w - f.MeasureWidth(text)) / 2, y + (h - f.Height) / 2);
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Field, 0, 0, Width, Height);
        int hh = HeaderH, rh = RowH, cw = CellW;
        Centered(g, "<", t.Text, 0, 0, cw, hh);
        Centered(g, ">", t.Text, Width - cw, 0, cw, hh);
        Centered(g, MonthNames[__month - 1] + " " + __year, t.Text, cw, 0, Width - 2 * cw, hh);
        for (int c = 0; c < 7; c++)
            Centered(g, DayNames[c], t.TextDisabled, c * cw, hh, cw, rh);

        DateTime day = FirstShown();
        for (int i = 0; i < 42; i++)
        {
            int x = (i % 7) * cw, y = hh + rh + (i / 7) * rh;
            bool inMonth = day.Month == __month;
            if (day == __value)
                g.FillRoundedRectangle(t.Accent, x + 1, y + 1, cw - 2, rh - 2, t.Radius);
            else if (day == DateTime.Today)
                g.DrawRoundedRectangle(new Pen(t.Accent, 1), x + 1.5f, y + 1.5f, cw - 3, rh - 3, t.Radius);

            Centered(g, day.Day.ToString(), day == __value ? t.AccentText : (inMonth ? t.Text : t.TextDisabled), x, y, cw, rh);
            day = day.AddDays(1);
        }

        g.DrawRectangle(new Pen(Focused ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);
    }
}

public class DateTimePicker : Control
{
    public override IconKind DefaultIcon => IconKind.CtlDateTimePicker;

    private DateTime __value = DateTime.Today;
    private Popup __popup = new Popup();
    private MonthCalendar __calendar = new MonthCalendar();

    public event Action ValueChanged;

    public DateTimePicker()
    {
        Focusable = true;
        __calendar.Value = __value;
        __calendar.ValueChanged += () => { Value = __calendar.Value; __popup.Close(); };
        __popup.Controls.Add(__calendar);
    }

    [Property("The current value.", Category = "Behavior")]
    public DateTime Value
    {
        get => __value;
        set
        {
            DateTime v = value.Date;
            if (v == __value)
                return;

            __value = v;
            __calendar.Value = v;
            Invalidate();
            if (ValueChanged != null)
                ValueChanged();
        }
    }

    public static string Format(DateTime d) => d.Year.ToString().PadLeft(4, '0') + "-" + d.Month.ToString().PadLeft(2, '0') + "-" + d.Day.ToString().PadLeft(2, '0');

    public string ValueText => Format(__value);
    public bool IsDroppedDown => __popup.IsOpen;

    public override Size GetPreferredSize() => new Size(Theme.Px(130), Font.Height + 2 * Theme.Px(6));

    public void DropDown()
    {
        if (__popup.IsOpen || Window == null)
            return;

        Size size = __calendar.GetPreferredSize();
        __calendar.SetBounds(0, 0, size.Width, size.Height);
        __popup.ShowBelow(this, size.Width, size.Height);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            if (__popup.IsOpen)
                __popup.Close();
            else
                DropDown();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case Key.Up: Value = __value.AddDays(1); e.Handled = true; break;
            case Key.Down:
                if ((e.Modifiers & Modifiers.Alt) != 0)
                    DropDown();
                else
                    Value = __value.AddDays(-1);

                e.Handled = true;
                break;
            case Key.PageUp: Value = __value.AddMonths(1); e.Handled = true; break;
            case Key.PageDown: Value = __value.AddMonths(-1); e.Handled = true; break;
            case Key.F4: DropDown(); e.Handled = true; break;
            case Key.Escape: __popup.Close(); break;
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(Enabled ? t.Field : t.FieldDisabled, 0, 0, Width, Height);
        g.DrawRectangle(new Pen(Focused ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);
        g.DrawString(ValueText, Font, Enabled ? ForeColor : t.TextDisabled, t.Px(6), (Height - Font.Height) / 2);
        int bw = Height, a = Math.Max(2, t.Px(4)), cx = Width - bw / 2, cy = Height / 2;
        Pen arrow = new Pen(Enabled ? t.Text : t.TextDisabled, 1);
        g.DrawLine(arrow, cx - a, cy - a / 2, cx, cy + a / 2, true);
        g.DrawLine(arrow, cx, cy + a / 2, cx + a, cy - a / 2, true);
    }
}
