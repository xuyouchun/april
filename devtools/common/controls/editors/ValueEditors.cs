/*
 *  April.DevTools.Controls.dll
 *
 *  The editors of the types of the libraries, for the property editor of the objects (ObjectPropertySource): DateTime (a calendar), Font (family, size, bold, italic), and
 *  Bitmap (a file chosen in a dialog). FontText and DateText are the texts that they read and write: `Segoe UI, 14, bold` and `2024-05-17 08:30:00`.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public static class DateText
{
    public static string Format(DateTime value)
    {
        return value.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public static bool TryParse(string text, out DateTime value)
    {
        return DateTime.TryParse(text.Trim(), out value);
    }
}

public static class FontText
{
    // `Family, size`, with `, bold` and `, italic` when the font has them.
    public static string Format(Font font)
    {
        return Format(font.Family, font.Size, font.Bold, font.Italic);
    }

    public static string Format(string family, int size, bool bold, bool italic)
    {
        return family + ", " + size + (bold ? ", bold" : "") + (italic ? ", italic" : "");
    }

    public static bool TryParse(string text, out string family, out int size, out bool bold, out bool italic)
    {
        family = "";
        size = 0;
        bold = false;
        italic = false;
        string[] parts = text.Split(',');
        if (parts.Length < 2)
            return false;

        family = parts[0].Trim();
        if (family.Length == 0 || !int.TryParse(parts[1].Trim(), out size) || size <= 0)
            return false;

        for (int i = 2; i < parts.Length; i++)
        {
            string flag = parts[i].Trim().ToLower();
            if (flag == "bold")
                bold = true;
            else if (flag == "italic")
                italic = true;
            else
                return false;
        }

        return true;
    }
}

// The days of a month: a click on a day picks it (the date keeps the time of the day that it had).
public class CalendarGrid : Control
{
    public int Year = 2000, Month = 1;
    public DateTime Selected = new DateTime(2000, 1, 1);
    public event Action<DateTime> DayPicked;

    private static string[] __days = new string[] { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };

    public CalendarGrid()
    {
        Focusable = true;
    }

    private int CellW => Math.Max(4, Width / 7);
    private int CellH => Math.Max(4, Height / 7);

    // The first day of the shown month is in the column of its day of the week.
    private int FirstColumn => (int)new DateTime(Year, Month, 1).DayOfWeek;

    // The day at the point; 0: none.
    public int DayAt(int x, int y)
    {
        int row = y / CellH - 1;
        int col = x / CellW;
        if (row < 0 || col < 0 || col > 6 || x < 0)
            return 0;

        int day = row * 7 + col - FirstColumn + 1;
        return day >= 1 && day <= DateTime.DaysInMonth(Year, Month) ? day : 0;
    }

    public void Move(int months)
    {
        DateTime d = new DateTime(Year, Month, 1).AddMonths(months);
        Year = d.Year;
        Month = d.Month;
        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        int day = DayAt(e.X, e.Y);
        if (e.Button == MouseButton.Left && day > 0 && DayPicked != null)
        {
            DateTime t = Selected;
            DayPicked(new DateTime(Year, Month, day, t.Hour, t.Minute, t.Second));
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Field, 0, 0, Width, Height);
        int w = CellW, h = CellH;
        Font f = Font;
        for (int c = 0; c < 7; c++)
            g.DrawString(__days[c], f, t.TextDisabled, c * w + (w - f.Height) / 2, (h - f.Height) / 2);

        int first = FirstColumn, count = DateTime.DaysInMonth(Year, Month);
        for (int day = 1; day <= count; day++)
        {
            int at = first + day - 1;
            int x = (at % 7) * w, y = (at / 7 + 1) * h;
            bool on = Selected.Year == Year && Selected.Month == Month && Selected.Day == day;
            if (on)
                g.FillRectangle(t.Selection, x + 1, y + 1, w - 2, h - 2);

            string text = "" + day;
            g.DrawString(text, f, on ? t.SelectionText : t.Text, x + (w - f.Height) / 2 - (day > 9 ? f.Height / 4 : 0), y + (h - f.Height) / 2);
        }
    }
}

// The dates: a calendar with the buttons of the months.
public class DateTimeEditor : DropDownEditor
{
    public override Control? CreateDropDown(PropertyCell cell, Action close)
    {
        Theme t = cell.Theme;
        DateTime current;
        if (!DateText.TryParse(cell.Value, out current))
            current = new DateTime(2000, 1, 1);

        Panel panel = new Panel();
        CalendarGrid grid = new CalendarGrid();
        grid.Selected = current;
        grid.Year = current.Year;
        grid.Month = current.Month;
        Label title = new Label("");
        Action show = () => { title.Text = grid.Year + "-" + (grid.Month < 10 ? "0" : "") + grid.Month; };
        Button prev = new Button("<");
        Button next = new Button(">");
        prev.AutoSize = false;
        next.AutoSize = false;
        prev.Click += () => { grid.Move(-1); show(); };
        next.Click += () => { grid.Move(1); show(); };
        grid.DayPicked += (DateTime d) => { cell.Commit(DateText.Format(d)); close(); };
        show();

        int w = t.Px(224), bar = t.Px(26);
        prev.SetBounds(0, 0, bar, bar);
        next.SetBounds(w - bar, 0, bar, bar);
        title.SetBounds(bar + t.Px(6), t.Px(3), w - 2 * bar - t.Px(12), bar - t.Px(6));
        grid.SetBounds(0, bar, w, t.Px(168));
        panel.Controls.Add(prev);
        panel.Controls.Add(title);
        panel.Controls.Add(next);
        panel.Controls.Add(grid);
        panel.SetBounds(0, 0, w, bar + t.Px(168));
        return panel;
    }
}

// The fonts: the family, the size in pixels, bold and italic, and the button that applies them.
public class FontEditor : DropDownEditor
{
    public override Control? CreateDropDown(PropertyCell cell, Action close)
    {
        Theme t = cell.Theme;
        string family;
        int size;
        bool bold, italic;
        if (!FontText.TryParse(cell.Value, out family, out size, out bold, out italic))
        {
            family = cell.Font.Family;
            size = cell.Font.Size;
            bold = false;
            italic = false;
        }

        Panel panel = new Panel();
        int rowH = t.Px(24), w = t.Px(240), label = t.Px(60), pad = t.Px(6);
        Label l1 = new Label("Family"), l2 = new Label("Size");
        TextBox familyBox = new TextBox(), sizeBox = new TextBox();
        familyBox.Text = family;
        sizeBox.Text = "" + size;
        CheckBox boldBox = new CheckBox("Bold"), italicBox = new CheckBox("Italic");
        boldBox.Checked = bold;
        italicBox.Checked = italic;
        Button apply = new Button("Apply");
        apply.AutoSize = false;
        Action doApply = () =>
        {
            int s;
            if (familyBox.Text.Trim().Length > 0 && int.TryParse(sizeBox.Text.Trim(), out s) && s > 0)
            {
                cell.Commit(FontText.Format(familyBox.Text.Trim(), s, boldBox.Checked, italicBox.Checked));
                close();
            }
        };
        apply.Click += doApply;
        familyBox.EnterPressed += doApply;
        sizeBox.EnterPressed += doApply;
        l1.SetBounds(pad, pad, label, rowH);
        familyBox.SetBounds(pad + label, pad, w - label - 2 * pad, rowH);
        l2.SetBounds(pad, 2 * pad + rowH, label, rowH);
        sizeBox.SetBounds(pad + label, 2 * pad + rowH, w - label - 2 * pad, rowH);
        boldBox.SetBounds(pad, 3 * pad + 2 * rowH, w / 2 - pad, rowH);
        italicBox.SetBounds(w / 2, 3 * pad + 2 * rowH, w / 2 - pad, rowH);
        apply.SetBounds(w - t.Px(80) - pad, 4 * pad + 3 * rowH, t.Px(80), rowH);
        panel.Controls.Add(l1);
        panel.Controls.Add(familyBox);
        panel.Controls.Add(l2);
        panel.Controls.Add(sizeBox);
        panel.Controls.Add(boldBox);
        panel.Controls.Add(italicBox);
        panel.Controls.Add(apply);
        panel.SetBounds(0, 0, w, 5 * pad + 4 * rowH);
        return panel;
    }
}

// The images: the path of a file, chosen in a dialog.
public class ImageEditor : DialogEditor
{
    public override string? Edit(PropertyCell cell)
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Image";
        dialog.Filter = "Images|*.png;*.bmp|All files|*.*";
        dialog.FileName = cell.Value;
        return dialog.ShowDialog(null) ? dialog.FileName : null;
    }
}
