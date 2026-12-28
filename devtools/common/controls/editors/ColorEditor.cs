/*
 *  April.DevTools.Controls.dll
 *
 *  ColorEditor: the editor of the colors. The field shows a swatch and the value; the drop-down area has three pages as the one of Visual Studio: Custom (a palette and the
 *  text `#rrggbb`), Web (the named colors) and System (the colors of the theme). The values are written as `#rrggbb` (`#aarrggbb` when the color is not opaque); a name of
 *  the Web page is read too.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public class NamedColor
{
    public string Name;
    public Color Value;

    public NamedColor(string name, Color value)
    {
        Name = name;
        Value = value;
    }
}

public static class ColorText
{
    private static List<NamedColor>? __web;

    private static string Two(int v)
    {
        string h = "0123456789abcdef";
        return h.Substring((v >> 4) & 15, 1) + h.Substring(v & 15, 1);
    }

    // `#rrggbb`, or `#aarrggbb` for a color that is not opaque.
    public static string Format(Color c)
    {
        return "#" + (c.A != 255 ? Two(c.A) : "") + Two(c.R) + Two(c.G) + Two(c.B);
    }

    private static int HexValue(string text)
    {
        int v = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = Char.ToLower(text[i]);
            int d = ch >= '0' && ch <= '9' ? ch - '0' : (ch >= 'a' && ch <= 'f' ? ch - 'a' + 10 : -1);
            if (d < 0)
                return -1;

            v = v * 16 + d;
        }

        return v;
    }

    // The color of `#rgb`, `#rrggbb`, `#aarrggbb`, or of the name of a web color (`Red`, `Color.Red`).
    public static bool TryParse(string text, out Color color)
    {
        color = Color.Black;
        string source = text.Trim();
        if (source.Length == 0)
            return false;

        if (source[0] != '#')
        {
            int dot = source.LastIndexOf('.');
            string name = (dot >= 0 ? source.Substring(dot + 1) : source).ToLower();
            List<NamedColor> web = Web();
            for (int i = 0; i < web.Count; i++)
                if (web[i].Name.ToLower() == name)
                {
                    color = web[i].Value;
                    return true;
                }

            return false;
        }

        string hex = source.Substring(1);
        if (hex.Length == 3)
            hex = hex.Substring(0, 1) + hex.Substring(0, 1) + hex.Substring(1, 1) + hex.Substring(1, 1) + hex.Substring(2, 1) + hex.Substring(2, 1);

        int a = 255, at = 0;
        if (hex.Length == 8)
        {
            a = HexValue(hex.Substring(0, 2));
            at = 2;
        }
        else if (hex.Length != 6)
            return false;

        int r = HexValue(hex.Substring(at, 2)), g = HexValue(hex.Substring(at + 2, 2)), b = HexValue(hex.Substring(at + 4, 2));
        if (a < 0 || r < 0 || g < 0 || b < 0)
            return false;

        color = Color.FromArgb(a, r, g, b);
        return true;
    }

    // The color of hue (0..360), saturation and lightness (0..100).
    public static Color FromHsl(int hue, int saturation, int lightness)
    {
        double h = (hue % 360) / 60.0, s = saturation / 100.0, l = lightness / 100.0;
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs(h % 2 - 1));
        double m = l - c / 2;
        double r = 0, g = 0, b = 0;
        int sector = (int)h;
        switch (sector)
        {
            case 0: r = c; g = x; break;
            case 1: r = x; g = c; break;
            case 2: g = c; b = x; break;
            case 3: g = x; b = c; break;
            case 4: r = x; b = c; break;
            default: r = c; b = x; break;
        }

        return Color.FromArgb((int)((r + m) * 255 + 0.5), (int)((g + m) * 255 + 0.5), (int)((b + m) * 255 + 0.5));
    }

    private static void Add(List<NamedColor> list, string name, int rgb)
    {
        list.Add(new NamedColor(name, Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255)));
    }

    // The named colors of the Web page.
    public static List<NamedColor> Web()
    {
        if (__web != null)
            return __web;

        List<NamedColor> list = new List<NamedColor>();
        list.Add(new NamedColor("Transparent", Color.Transparent));
        Add(list, "Black", 0x000000); Add(list, "White", 0xFFFFFF); Add(list, "Red", 0xFF0000); Add(list, "Lime", 0x00FF00);
        Add(list, "Blue", 0x0000FF); Add(list, "Yellow", 0xFFFF00); Add(list, "Cyan", 0x00FFFF); Add(list, "Magenta", 0xFF00FF);
        Add(list, "Gray", 0x808080); Add(list, "LightGray", 0xD3D3D3); Add(list, "DarkGray", 0xA9A9A9); Add(list, "Silver", 0xC0C0C0);
        Add(list, "Maroon", 0x800000); Add(list, "Green", 0x008000); Add(list, "Navy", 0x000080); Add(list, "Olive", 0x808000);
        Add(list, "Purple", 0x800080); Add(list, "Teal", 0x008080); Add(list, "Orange", 0xFFA500); Add(list, "Brown", 0xA52A2A);
        Add(list, "Pink", 0xFFC0CB); Add(list, "Gold", 0xFFD700); Add(list, "Crimson", 0xDC143C); Add(list, "CornflowerBlue", 0x6495ED);
        Add(list, "DodgerBlue", 0x1E90FF); Add(list, "SkyBlue", 0x87CEEB); Add(list, "SteelBlue", 0x4682B4); Add(list, "Turquoise", 0x40E0D0);
        Add(list, "SeaGreen", 0x2E8B57); Add(list, "ForestGreen", 0x228B22); Add(list, "Khaki", 0xF0E68C); Add(list, "Coral", 0xFF7F50);
        Add(list, "Salmon", 0xFA8072); Add(list, "Tomato", 0xFF6347); Add(list, "Firebrick", 0xB22222); Add(list, "Chocolate", 0xD2691E);
        Add(list, "Violet", 0xEE82EE); Add(list, "Orchid", 0xDA70D6); Add(list, "Indigo", 0x4B0082); Add(list, "Lavender", 0xE6E6FA);
        Add(list, "Tan", 0xD2B48C); Add(list, "Wheat", 0xF5DEB3); Add(list, "Beige", 0xF5F5DC); Add(list, "Ivory", 0xFFFFF0);
        Add(list, "SlateGray", 0x708090); Add(list, "DimGray", 0x696969); Add(list, "Gainsboro", 0xDCDCDC); Add(list, "WhiteSmoke", 0xF5F5F5);
        __web = list;
        return list;
    }

    // The colors of a theme, with the names of its fields (the System page).
    public static List<NamedColor> System(Theme t)
    {
        List<NamedColor> list = new List<NamedColor>();
        list.Add(new NamedColor("Window", t.Window));
        list.Add(new NamedColor("Panel", t.Panel));
        list.Add(new NamedColor("Field", t.Field));
        list.Add(new NamedColor("Text", t.Text));
        list.Add(new NamedColor("TextDisabled", t.TextDisabled));
        list.Add(new NamedColor("Border", t.Border));
        list.Add(new NamedColor("BorderFocus", t.BorderFocus));
        list.Add(new NamedColor("ButtonFace", t.ButtonFace));
        list.Add(new NamedColor("ButtonHover", t.ButtonHover));
        list.Add(new NamedColor("ButtonPressed", t.ButtonPressed));
        list.Add(new NamedColor("Selection", t.Selection));
        list.Add(new NamedColor("SelectionText", t.SelectionText));
        list.Add(new NamedColor("Accent", t.Accent));
        list.Add(new NamedColor("AccentText", t.AccentText));
        list.Add(new NamedColor("ScrollTrack", t.ScrollTrack));
        list.Add(new NamedColor("ScrollThumb", t.ScrollThumb));
        return list;
    }
}

// A grid of the swatches of colors: the pointer shows the name of the one under it (Hovered), a click picks it (Picked).
public class ColorGrid : Control
{
    public List<NamedColor> Colors = new List<NamedColor>();
    public int Columns = 8;
    public Color Current = Color.Transparent;
    public bool HasCurrent;
    public event Action<NamedColor> Picked;
    public event Action<string> Hovered;

    private int __hover = -1;

    public ColorGrid()
    {
        Focusable = true;
    }

    private int CellSize => Math.Max(4, Width / Math.Max(1, Columns));

    // The index of the color at the point; -1: none.
    public int IndexAt(int x, int y)
    {
        int size = CellSize;
        int index = (y / size) * Columns + x / size;
        if (x < 0 || y < 0 || x >= size * Columns || index >= Colors.Count)
            return -1;

        return index;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        int at = IndexAt(e.X, e.Y);
        if (at != __hover)
        {
            __hover = at;
            Invalidate();
            if (Hovered != null)
                Hovered(at < 0 ? "" : Colors[at].Name);
        }
    }

    public override void OnMouseLeave()
    {
        __hover = -1;
        Invalidate();
        if (Hovered != null)
            Hovered("");
    }

    public override void OnMouseDown(MouseEvent e)
    {
        int at = IndexAt(e.X, e.Y);
        if (e.Button == MouseButton.Left && at >= 0 && Picked != null)
            Picked(Colors[at]);
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Field, 0, 0, Width, Height);
        int size = CellSize;
        Pen border = new Pen(t.Border, 1);
        Pen mark = new Pen(t.BorderFocus, 2);
        for (int i = 0; i < Colors.Count; i++)
        {
            int x = (i % Columns) * size, y = (i / Columns) * size;
            Color c = Colors[i].Value;
            if (c.A == 0)
            {
                g.FillRectangle(t.Field, x + 1, y + 1, size - 2, size - 2);
                g.DrawLine(border, x + 2, y + size - 3, x + size - 3, y + 2, true);
            }
            else
                g.FillRectangle(c, x + 1, y + 1, size - 2, size - 2);

            g.DrawRectangle(border, x + 1, y + 1, size - 3, size - 3);
            if (i == __hover || (HasCurrent && Colors[i].Value == Current))
                g.DrawRectangle(mark, x, y, size - 1, size - 1);
        }
    }
}

// The colors: a swatch before the value, and the three pages in the drop-down area.
public class ColorEditor : DropDownEditor
{
    public override bool HasBefore => true;

    public override void DrawBefore(Graphics g, Rectangle area, PropertyCell cell)
    {
        Theme t = cell.Theme;
        Color c;
        if (ColorText.TryParse(cell.Value, out c) && c.A != 0)
            g.FillRectangle(c, area.X, area.Y, area.Width, area.Height);
        else
        {
            g.FillRectangle(t.Field, area.X, area.Y, area.Width, area.Height);
            g.DrawLine(new Pen(t.TextDisabled, 1), area.X + 1, area.Y + area.Height - 2, area.X + area.Width - 2, area.Y + 1, true);
        }

        g.DrawRectangle(new Pen(t.Border, 1), area.X, area.Y, area.Width - 1, area.Height - 1);
    }

    // The page with a grid of colors and a line that says the name of the one under the pointer.
    private TabPage GridPage(string title, List<NamedColor> colors, int columns, PropertyCell cell, Action close, bool hasCurrent, Color current)
    {
        TabPage page = new TabPage(title);
        ColorGrid grid = new ColorGrid();
        grid.Colors = colors;
        grid.Columns = columns;
        grid.HasCurrent = hasCurrent;
        grid.Current = current;
        Label name = new Label("");
        grid.Hovered += (string n) => { name.Text = n; };
        grid.Picked += (NamedColor c) => { cell.Commit(ColorText.Format(c.Value)); close(); };
        page.Controls.Add(grid);
        page.Controls.Add(name);
        page.Resized += () =>
        {
            Theme t = page.Theme;
            int h = t.Px(20);
            int rows = (colors.Count + columns - 1) / columns;
            int size = Math.Max(4, page.Width / columns);
            grid.SetBounds(0, 0, size * columns, Math.Min(rows * size, Math.Max(0, page.Height - h)));
            name.SetBounds(t.Px(4), grid.Height + t.Px(2), Math.Max(0, page.Width - t.Px(8)), h);
        };
        return page;
    }

    // The custom page: a palette of hues and lightness, and the text of the color.
    private TabPage CustomPage(PropertyCell cell, Action close, bool hasCurrent, Color current)
    {
        List<NamedColor> palette = new List<NamedColor>();
        for (int l = 0; l < 7; l++)
            for (int h = 0; h < 12; h++)
                palette.Add(new NamedColor(ColorText.Format(ColorText.FromHsl(h * 30, 85, 90 - l * 12)), ColorText.FromHsl(h * 30, 85, 90 - l * 12)));

        for (int i = 0; i < 12; i++)
        {
            int v = i * 255 / 11;
            palette.Add(new NamedColor(ColorText.Format(Color.FromArgb(v, v, v)), Color.FromArgb(v, v, v)));
        }

        TabPage page = new TabPage("Custom");
        ColorGrid grid = new ColorGrid();
        grid.Colors = palette;
        grid.Columns = 12;
        grid.HasCurrent = hasCurrent;
        grid.Current = current;
        TextBox box = new TextBox();
        box.Text = cell.Value;
        Label hint = new Label("#rrggbb");
        grid.Picked += (NamedColor c) => { box.Text = ColorText.Format(c.Value); cell.Commit(box.Text); close(); };
        box.EnterPressed += () =>
        {
            Color parsed;
            if (ColorText.TryParse(box.Text, out parsed))
            {
                cell.Commit(ColorText.Format(parsed));
                close();
            }
        };
        page.Controls.Add(grid);
        page.Controls.Add(box);
        page.Controls.Add(hint);
        page.Resized += () =>
        {
            Theme t = page.Theme;
            int size = Math.Max(4, page.Width / 12);
            grid.SetBounds(0, 0, size * 12, size * 8);
            int y = grid.Height + t.Px(4);
            hint.SetBounds(t.Px(4), y, t.Px(60), t.Px(22));
            box.SetBounds(t.Px(66), y, Math.Max(0, page.Width - t.Px(70)), t.Px(22));
        };
        return page;
    }

    public override Control? CreateDropDown(PropertyCell cell, Action close)
    {
        Theme t = cell.Theme;
        Color current;
        bool has = ColorText.TryParse(cell.Value, out current);
        TabControl tabs = new TabControl();
        tabs.AddPage(CustomPage(cell, close, has, current));
        tabs.AddPage(GridPage("Web", ColorText.Web(), 8, cell, close, has, current));
        tabs.AddPage(GridPage("System", ColorText.System(t), 4, cell, close, has, current));
        tabs.SetBounds(0, 0, t.Px(264), t.Px(250));
        tabs.LayoutChildren();
        return tabs;
    }
}
