/*
 *  April.Ide.Wizard.dll
 *
 *  TemplateList: the templates of the first page of the wizard: a row has an icon, the name, the description (two lines at most) and the tags. A click selects, a double click goes on.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Workspace;

public class TemplateList : RowsControl
{
    private List<ProjectTemplate> __items = new List<ProjectTemplate>();
    private int __selected = -1;

    public event Action SelectionChanged;
    public event Action ItemActivated;

    public TemplateList()
    {
        Border = false;
    }

    public override int RowCount => __items.Count;

    public int Count => __items.Count;

    public ProjectTemplate this[int index] => __items[index];

    public void SetItems(List<ProjectTemplate> items)
    {
        string? keep = SelectedTemplate == null ? null : SelectedTemplate.Id;
        __items = items;
        __selected = -1;
        for (int i = 0; i < __items.Count; i++)
            if (keep != null && __items[i].Id == keep)
                __selected = i;

        if (__selected < 0 && __items.Count > 0)
            __selected = 0;

        RefreshRows();
        if (SelectionChanged != null)
            SelectionChanged();
    }

    public override string? GetCopyText() => SelectedTemplate == null ? null : SelectedTemplate.Name;

    public ProjectTemplate? SelectedTemplate => __selected >= 0 && __selected < __items.Count ? __items[__selected] : null;

    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= __items.Count ? -1 : value;
            if (v != __selected)
            {
                __selected = v;
                EnsureVisible(v);
                Invalidate();
                if (SelectionChanged != null)
                    SelectionChanged();
            }
        }
    }

    public bool Select(string id)
    {
        for (int i = 0; i < __items.Count; i++)
            if (__items[i].Id == id)
            {
                SelectedIndex = i;
                return true;
            }

        return false;
    }

    // The icon of a template.
    public static IconKind IconOf(ProjectTemplate t)
    {
        switch (t.Icon)
        {
            case "console": return IconKind.TemplateConsole;
            case "forms": return IconKind.TemplateForms;
            case "library": return IconKind.TemplateLibrary;
        }

        return IconKind.TemplateEmpty;
    }

    private int Pad => Theme.Px(8);

    public override void LayoutChildren()
    {
        int h = ItemHeight;
        if (RowHeight != h)
            RowHeight = h;

        base.LayoutChildren();
    }

    // The lines of the description that fit the width, two at most (the last one ends with ... when there is more).
    private List<string> Lines(string text, int width)
    {
        List<string> lines = new List<string>();
        string[] words = text.Split(' ');
        string line = "";
        for (int i = 0; i < words.Length; i++)
        {
            string next = line.Length == 0 ? words[i] : line + " " + words[i];
            if (Font.MeasureWidth(next) <= width || line.Length == 0)
            {
                line = next;
                continue;
            }

            lines.Add(line);
            line = words[i];
            if (lines.Count == 2)
                break;
        }

        if (lines.Count < 2 && line.Length > 0)
            lines.Add(line);
        else if (lines.Count == 2 && line.Length > 0)
            lines[1] = Ellipsis(lines[1], width);

        return lines;
    }

    private string Ellipsis(string text, int width)
    {
        string t = text;
        while (t.Length > 1 && Font.MeasureWidth(t + "...") > width)
            t = t.Substring(0, t.Length - 1);

        return t + "...";
    }

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Theme t = Theme;
        ProjectTemplate item = __items[index];
        bool selected = index == __selected;
        Font f = Font;

        if (selected)
        {
            g.FillRoundedRectangle(Focused ? t.ButtonHover : t.SelectionInactive, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2, t.Radius);
            g.DrawRoundedRectangle(new Pen(Focused ? t.Accent : t.Border, t.BorderWidth), r.X + 1.5f, r.Y + 1.5f, r.Width - 3, r.Height - 3, t.Radius);
        }

        int icon = Theme.Px(32);
        int x = r.X + Pad + 2;
        int y = r.Y + Pad;
        Icons.Draw(g, IconOf(item), x, y, icon, t.Text);

        int tx = x + icon + Pad + 2;
        int width = r.Width - tx - Pad;
        g.DrawString(item.Name, f, t.Text, tx, y);
        y += f.Height + 2;

        List<string> lines = Lines(item.Description, width);
        for (int i = 0; i < lines.Count; i++)
        {
            g.DrawString(lines[i], f, t.TextDisabled, tx, y);
            y += f.Height;
        }

        y += Theme.Px(4);
        TagChips.Draw(g, t, f, item.Tags, tx, y, r.X + r.Width - Pad);
    }

    // The height of a row: the name, two lines of the description, the tags.
    public int ItemHeight => Pad * 2 + Font.Height * 4 + Theme.Px(14);

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        int row = RowAt(e.Y);
        if (row >= 0)
        {
            SelectedIndex = row;
            if (e.Clicks >= 2 && ItemActivated != null)
                ItemActivated();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        int n = __items.Count;
        if (n == 0)
            return;

        switch (e.Key)
        {
            case Key.Up: SelectedIndex = Math.Max(0, __selected - 1); break;
            case Key.Down: SelectedIndex = Math.Min(n - 1, __selected + 1); break;
            case Key.Home: SelectedIndex = 0; break;
            case Key.End: SelectedIndex = n - 1; break;
            default:
                return;
        }

        e.Handled = true;
    }
}

// The tags as small rounded boxes (the way that the templates of Visual Studio show them).
public static class TagChips
{
    // The width that the chips take.
    public static int Measure(Theme t, Font f, List<string> tags)
    {
        int w = 0;
        for (int i = 0; i < tags.Count; i++)
            w += f.MeasureWidth(tags[i]) + t.Px(16) + t.Px(6);

        return w;
    }

    // Draws the chips from (x, y) on, as many as fit before `right`; returns the x after the last one.
    public static int Draw(Graphics g, Theme t, Font f, List<string> tags, int x, int y, int right)
    {
        int h = f.Height + t.Px(6);
        for (int i = 0; i < tags.Count; i++)
        {
            int w = f.MeasureWidth(tags[i]) + t.Px(16);
            if (x + w > right)
                break;

            g.FillRoundedRectangle(t.ButtonFace, x, y, w, h, t.Radius);
            g.DrawString(tags[i], f, t.Text, x + t.Px(8), y + (h - f.Height) / 2);
            x += w + t.Px(6);
        }

        return x;
    }
}
