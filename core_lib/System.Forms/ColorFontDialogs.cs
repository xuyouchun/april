/*
 *  System.Forms.dll
 *
 *  ColorDialog and FontDialog: the dialogs that choose a color and a font. They are drawn by the library (the system has no such dialogs for every platform) in a modal
 *  window (Window.ShowDialog): a window of the dialog is made when ShowDialog is called, the values of the component are what the user chose when it returns true.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

// The base of the windows of the dialogs: the buttons OK and Cancel at the bottom right, a fixed size.
internal class DialogWindow : Window
{
    public Button Ok = new Button("OK");
    public Button Cancel = new Button("Cancel");
    protected int Bottom;               // the top of the row of the buttons

    public DialogWindow(string title, int width, int height, Window? owner) : base(title, width, height, WindowFlags.NoMinimize, owner)
    {
        Theme t = Theme;
        Ok.AutoSize = false;
        Cancel.AutoSize = false;
        Controls.Add(Ok);
        Controls.Add(Cancel);
        int bw = t.Px(80), bh = Ok.GetPreferredSize().Height;
        Bottom = Height - bh - t.Px(12);
        Cancel.SetBounds(Width - bw - t.Px(12), Bottom, bw, bh);
        Ok.SetBounds(Width - 2 * bw - t.Px(20), Bottom, bw, bh);
        Ok.DialogResult = System.Forms.DialogResult.OK;
        Cancel.DialogResult = System.Forms.DialogResult.Cancel;
        Ok.IsDefault = true;
        AcceptButton = Ok;
        CancelButton = Cancel;
    }

    protected Label MakeLabel(string text, int x, int y)
    {
        Label l = new Label(text);
        Controls.Add(l);
        Size s = l.GetPreferredSize();
        l.SetBounds(x, y, Math.Max(s.Width, Theme.Px(40)), s.Height);
        return l;
    }
}

// A grid of colors to choose from.
internal class SwatchGrid : Control
{
    public const int Columns = 8, Rows = 6;
    public Color[] Colors = new Color[Columns * Rows];
    public int Selected = -1;
    public event Action Chosen;

    public SwatchGrid()
    {
        Focusable = false;
        for (int c = 0; c < Columns; c++)
        {
            int gray = 255 * c / (Columns - 1);
            Colors[c] = Color.FromArgb(gray, gray, gray);
        }

        // the rows below: the hues from light to dark
        for (int r = 1; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                float hue = 360.0f * c / Columns;
                float light = r == 1 ? 0.8f : (r == 2 ? 0.65f : (r == 3 ? 0.5f : (r == 4 ? 0.35f : 0.2f)));
                Colors[r * Columns + c] = FromHsl(hue, 0.85f, light);
            }
        }
    }

    public static Color FromHsl(float hue, float s, float l)
    {
        float q = l < 0.5f ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
        return Color.FromArgb(Channel(p, q, hue + 120), Channel(p, q, hue), Channel(p, q, hue - 120));
    }

    private static int Channel(float p, float q, float h)
    {
        if (h < 0) h += 360;
        if (h >= 360) h -= 360;
        float v = h < 60 ? p + (q - p) * h / 60 : (h < 180 ? q : (h < 240 ? p + (q - p) * (240 - h) / 60 : p));
        return (int)(v * 255 + 0.5f);
    }

    private int Cell => Math.Min(Width / Columns, Height / Rows);

    public override void OnMouseDown(MouseEvent e)
    {
        int cell = Cell;
        if (cell <= 0 || e.X < 0 || e.Y < 0)
            return;

        int c = e.X / cell, r = e.Y / cell;
        if (c >= Columns || r >= Rows)
            return;

        Selected = r * Columns + c;
        Invalidate();
        if (Chosen != null)
            Chosen();
    }

    public override void OnPaint(Graphics g)
    {
        int cell = Cell;
        for (int i = 0; i < Colors.Length; i++)
        {
            int x = (i % Columns) * cell, y = (i / Columns) * cell;
            g.FillRectangle(Colors[i], x + 1, y + 1, cell - 2, cell - 2);
            if (i == Selected)
                g.DrawRectangle(new Pen(Theme.Text, 2), x, y, cell, cell);
        }
    }
}

// Chooses a color.
public class ColorDialog : Component
{
    public override IconKind DefaultIcon => IconKind.CmpDialog;

    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title { get; set; } = "Color";
    [Property("The color that the dialog shows first, and the one that the user chose.", Category = "Appearance")]
    public Color Color { get; set; } = Color.Black;

    // Shows the dialog; true if the user pressed OK (Color is the chosen one then).
    public bool ShowDialog(Window? owner)
    {
        ColorDialogWindow w = new ColorDialogWindow(Title, Color, owner);
        if (w.ShowDialog() != DialogResult.OK)
            return false;

        Color = w.Chosen;
        return true;
    }

    public bool ShowDialog() => ShowDialog(null);
}

internal class ColorDialogWindow : DialogWindow
{
    public Color Chosen;
    private SwatchGrid __grid = new SwatchGrid();
    private TextBox __hex = new TextBox();
    private NumericUpDown __r = new NumericUpDown(), __g = new NumericUpDown(), __b = new NumericUpDown();
    private Panel __preview = new Panel();
    private bool __busy;

    public ColorDialogWindow(string title, Color start, Window? owner) : base(title, 380, 270, owner)
    {
        Theme t = Theme;
        int m = t.Px(12), cell = t.Px(26);
        __grid.SetBounds(m, m, cell * SwatchGrid.Columns, cell * SwatchGrid.Rows);
        Controls.Add(__grid);

        int x = m + cell * SwatchGrid.Columns + m, w = Width - x - m, fh = t.Px(26), y = m;
        __preview.Border = true;
        __preview.SetBounds(x, y, w, t.Px(40));
        Controls.Add(__preview);
        y += t.Px(40) + m;

        MakeLabel("Hex", x, y + t.Px(4));
        __hex.SetBounds(x + t.Px(34), y, w - t.Px(34), fh);
        Controls.Add(__hex);
        y += fh + t.Px(8);

        NumericUpDown[] boxes = new NumericUpDown[] { __r, __g, __b };
        string[] names = new string[] { "R", "G", "B" };
        for (int i = 0; i < 3; i++)
        {
            MakeLabel(names[i], x, y + t.Px(4));
            boxes[i].Minimum = 0;
            boxes[i].Maximum = 255;
            boxes[i].SetBounds(x + t.Px(34), y, w - t.Px(34), fh);
            Controls.Add(boxes[i]);
            y += fh + t.Px(6);
        }

        __grid.Chosen += () => { Set(__grid.Colors[__grid.Selected]); };
        __hex.EnterPressed += HexEntered;
        __r.ValueChanged += FromBoxes;
        __g.ValueChanged += FromBoxes;
        __b.ValueChanged += FromBoxes;
        Set(start);
    }

    public static string HexOf(Color c) => "#" + Two(c.R) + Two(c.G) + Two(c.B);

    private static string Two(int v) => "0123456789ABCDEF".Substring(v / 16, 1) + "0123456789ABCDEF".Substring(v % 16, 1);

    // Parses #RRGGBB or RRGGBB; false when it is not a color.
    public static bool ParseHex(string text, out Color color)
    {
        color = Color.Black;
        string h = text.Trim();
        if (h.StartsWith("#"))
            h = h.Substring(1);

        if (h.Length != 6)
            return false;

        int[] v = new int[3];
        for (int i = 0; i < 3; i++)
        {
            int hi = "0123456789ABCDEF".IndexOf(h.Substring(i * 2, 1).ToUpper()), lo = "0123456789ABCDEF".IndexOf(h.Substring(i * 2 + 1, 1).ToUpper());
            if (hi < 0 || lo < 0)
                return false;

            v[i] = hi * 16 + lo;
        }

        color = Color.FromArgb(v[0], v[1], v[2]);
        return true;
    }

    private void Set(Color c)
    {
        __busy = true;
        Chosen = c;
        __hex.Text = HexOf(c);
        __r.Value = c.R;
        __g.Value = c.G;
        __b.Value = c.B;
        __preview.BackColor = c;
        __busy = false;
        Invalidate();
    }

    private void HexEntered()
    {
        Color c;
        if (ParseHex(__hex.Text, out c))
            Set(c);
        else
            __hex.Text = HexOf(Chosen);
    }

    private void FromBoxes()
    {
        if (!__busy)
            Set(Color.FromArgb((int)__r.Value, (int)__g.Value, (int)__b.Value));
    }
}

// Chooses a font: the family, the size (pixels), bold and italic.
public class FontDialog : Component
{
    public override IconKind DefaultIcon => IconKind.CmpDialog;

    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title { get; set; } = "Font";

    // The font to start with; the font that was chosen after ShowDialog returned true.
    [Property("The family of the font that the dialog shows first.", Category = "Appearance")]
    public string Family { get; set; } = "";
    [Property("The size of the font that the dialog shows first.", Category = "Appearance")]
    public int Size { get; set; } = 14;
    [Property("Whether the font that the dialog shows first is bold.", Category = "Appearance", Default = false)]
    public bool Bold { get; set; }
    [Property("Whether the font that the dialog shows first is italic.", Category = "Appearance", Default = false)]
    public bool Italic { get; set; }

    public bool ShowDialog(Window? owner)
    {
        FontDialogWindow w = new FontDialogWindow(Title, Family, Size, Bold, Italic, owner);
        if (w.ShowDialog() != DialogResult.OK)
            return false;

        Family = w.FamilyName;
        Size = w.SizeValue;
        Bold = w.IsBold;
        Italic = w.IsItalic;
        return true;
    }

    public bool ShowDialog() => ShowDialog(null);

    // The font that the dialog describes.
    public Font MakeFont() => new Font(Family.Length == 0 ? "builtin" : Family, Size, Bold, Italic);
}

internal class FontDialogWindow : DialogWindow
{
    private ComboBox __family = new ComboBox();
    private NumericUpDown __size = new NumericUpDown();
    private CheckBox __bold = new CheckBox("Bold"), __italic = new CheckBox("Italic");
    private Label __sample = new Label("AaBbYyZz 0123");
    private Panel __box = new Panel();

    public string FamilyName => __family.SelectedIndex >= 0 ? __family.TextAt(__family.SelectedIndex) : "";
    public int SizeValue => (int)__size.Value;
    public bool IsBold => __bold.Checked;
    public bool IsItalic => __italic.Checked;

    public FontDialogWindow(string title, string family, int size, bool bold, bool italic, Window? owner) : base(title, 360, 290, owner)
    {
        Theme t = Theme;
        int m = t.Px(12), fh = t.Px(26), w = Width - 2 * m, y = m;

        MakeLabel("Font", m, y);
        y += t.Px(20);
        __family.SetBounds(m, y, w, fh);
        string[] names;
        try
        {
            names = Font.Families();
        }
        catch (Exception)
        {
            names = new string[0];
        }

        __family.Add("builtin");
        for (int i = 0; i < names.Length; i++)
            if (names[i] != "builtin")
                __family.Add(names[i]);

        int at = 0;
        for (int i = 0; i < __family.Count; i++)
            if (__family.TextAt(i) == family)
                at = i;

        __family.SelectedIndex = at;
        Controls.Add(__family);
        y += fh + m;

        MakeLabel("Size", m, y + t.Px(4));
        __size.Minimum = 6;
        __size.Maximum = 96;
        __size.Value = size;
        __size.SetBounds(m + t.Px(50), y, t.Px(90), fh);
        Controls.Add(__size);
        __bold.Checked = bold;
        __italic.Checked = italic;
        __bold.SetBounds(m + t.Px(160), y, t.Px(70), fh);
        __italic.SetBounds(m + t.Px(240), y, t.Px(80), fh);
        Controls.Add(__bold);
        Controls.Add(__italic);
        y += fh + m;

        __box.Border = true;
        __box.SetBounds(m, y, w, Bottom - y - m);
        Controls.Add(__box);
        __sample.AutoSize = false;
        __sample.SetBounds(t.Px(8), t.Px(8), __box.Width - t.Px(16), __box.Height - t.Px(16));
        __box.Controls.Add(__sample);

        __family.SelectionChanged += Preview;
        __size.ValueChanged += Preview;
        __bold.CheckedChanged += Preview;
        __italic.CheckedChanged += Preview;
        Preview();
    }

    private void Preview()
    {
        try
        {
            __sample.Font = new Font(FamilyName.Length == 0 ? "builtin" : FamilyName, Math.Max(6, SizeValue), IsBold, IsItalic);
        }
        catch (Exception)
        {
        }

        __sample.Invalidate();
    }
}
