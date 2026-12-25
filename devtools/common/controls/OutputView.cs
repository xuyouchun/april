/*
 *  April.DevTools.Controls.dll
 *
 *  OutputView: the lines of the output of a tool (build, run) in a list. A line that is an error or a warning has its color and tells its place (path, line,
 *  column) when it is activated (a double click or Enter).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Processes;

public enum OutputKind : int
{
    Normal = 0,
    Error,
    Warning,
    Info,
}

public class OutputLine
{
    public string Text = "";
    public OutputKind Kind;
    public Diagnostic? Diagnostic;          // the place that an error or a warning has

    public OutputLine(string text, OutputKind kind)
    {
        Text = text;
        Kind = kind;
    }
}

public class OutputView : RowsControl
{
    private List<OutputLine> __lines = new List<OutputLine>();
    private int __selected = -1;
    private bool __autoScroll = true;

    public event Action<OutputLine> LineActivated;

    public Color ErrorColor = Color.FromArgb(205, 49, 49);
    public Color WarningColor = Color.FromArgb(191, 135, 0);
    public Color InfoColor = Color.FromArgb(0, 120, 190);

    public OutputView()
    {
        // The right button: copy the line that it is on, or everything.
        ContextMenu menu = new ContextMenu();
        MenuItem copy = menu.Add("Copy", () => { if (__selected >= 0) Host.SetClipboardText(__lines[__selected].Text); });
        MenuItem all = menu.Add("Copy All", () => { Host.SetClipboardText(GetText()); });
        menu.Opening += () => { copy.Enabled = __selected >= 0; all.Enabled = __lines.Count > 0; };
        ContextMenu = menu;
    }

    public override int RowCount => __lines.Count;

    // The width of the longest line (kept: a line is added often).
    private int __textWidth;

    public override int ContentWidth => __textWidth;

    private void Measure(OutputLine line)
    {
        Theme t = Theme;
        int w = t.Px(6) + Font_().MeasureWidth(line.Text) + t.Px(8) + (line.Kind != OutputKind.Normal ? Math.Min(Icons.RowSize(t), RowHeight - 2) + t.Px(6) : 0);
        if (w > __textWidth)
            __textWidth = w;
    }

    private Font Font_() => Theme.MonoFont;

    public int Count => __lines.Count;

    public OutputLine this[int index] => __lines[index];

    // The view goes to the end when a line is added.
    public bool AutoScroll
    {
        get => __autoScroll;
        set { __autoScroll = value; }
    }

    public OutputLine? SelectedLine => __selected >= 0 ? __lines[__selected] : null;

    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= __lines.Count ? -1 : value;
            if (v != __selected)
            {
                __selected = v;
                EnsureVisible(v);
                Invalidate();
            }
        }
    }

    public OutputLine Add(string text, OutputKind kind)
    {
        OutputLine line = new OutputLine(text, kind);
        Add(line);
        return line;
    }

    public void Add(OutputLine line)
    {
        __lines.Add(line);
        Measure(line);
        RefreshRows();
        if (__autoScroll)
            EnsureVisible(__lines.Count - 1);
    }

    // The line of the tool: the kind is found from the text ("* error ...", "* warning ...").
    public OutputLine AddToolLine(string text)
    {
        string t = DiagnosticParser.StripColors(text);
        OutputKind kind = t.StartsWith("* error") ? OutputKind.Error : (t.StartsWith("* warning") ? OutputKind.Warning : OutputKind.Normal);
        return Add(t, kind);
    }

    // Adds the lines of a result: every line, and the places of the diagnostics are put to the lines that start them.
    public void AddResult(ToolResult result)
    {
        int d = 0;
        for (int i = 0; i < result.Lines.Count; i++)
        {
            OutputLine line = AddToolLine(result.Lines[i]);
            if (line.Kind != OutputKind.Normal && d < result.Diagnostics.Count)
                line.Diagnostic = result.Diagnostics[d++];
        }
    }

    public void Clear()
    {
        __lines.Clear();
        __selected = -1;
        __textWidth = 0;
        RefreshRows();
    }

    // Everything as text, a line each.
    public string GetText()
    {
        string s = "";
        for (int i = 0; i < __lines.Count; i++)
            s += __lines[i].Text + "\n";

        return s;
    }

    private Font LineFont => Theme.MonoFont;

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Theme t = Theme;
        OutputLine line = __lines[index];
        bool selected = index == __selected;

        if (selected)
            g.FillRectangle(Focused ? t.Selection : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);

        Color color = ForeColor;
        switch (line.Kind)
        {
            case OutputKind.Error: color = ErrorColor; break;
            case OutputKind.Warning: color = WarningColor; break;
            case OutputKind.Info: color = InfoColor; break;
        }

        if (selected && Focused)
            color = t.SelectionText;

        Font f = LineFont;
        int x = r.X + t.Px(6);

        // The lines that are an error, a warning or a note have the icon of it (the lines of the program that runs have none).
        if (line.Kind != OutputKind.Normal)
        {
            int size = Math.Min(Icons.RowSize(t), r.Height - 2);
            IconKind kind = line.Kind == OutputKind.Error ? IconKind.Error : (line.Kind == OutputKind.Warning ? IconKind.Warning : IconKind.Info);
            Icons.Draw(g, kind, x, r.Y + (r.Height - size) / 2, size, color);
            x += size + t.Px(6);
        }

        g.DrawString(line.Text, f, color, x, r.Y + (r.Height - f.Height) / 2);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left && e.Button != MouseButton.Right)
            return;

        int row = RowAt(e.Y);
        if (row < 0)
            return;

        SelectedIndex = row;
        if (e.Button == MouseButton.Left && e.Clicks >= 2)
            Activate();
    }

    // Ctrl+C: the selected line, or all the lines when none is selected.
    public override string? GetCopyText()
    {
        if (__lines.Count == 0)
            return null;

        return __selected >= 0 ? __lines[__selected].Text : GetText();
    }

    public override void OnKeyDown(KeyEvent e)
    {
        int n = __lines.Count;
        if (n == 0)
            return;

        switch (e.Key)
        {
            case Key.Up: SelectedIndex = Math.Max(0, __selected - 1); break;
            case Key.Down: SelectedIndex = Math.Min(n - 1, __selected + 1); break;
            case Key.PageUp: SelectedIndex = Math.Max(0, __selected - PageRows); break;
            case Key.PageDown: SelectedIndex = Math.Min(n - 1, __selected + PageRows); break;
            case Key.Home: SelectedIndex = 0; break;
            case Key.End: SelectedIndex = n - 1; break;
            case Key.Enter: Activate(); break;
            default: return;
        }

        e.Handled = true;
    }

    private void Activate()
    {
        OutputLine? line = SelectedLine;
        if (line != null && LineActivated != null)
            LineActivated(line);
    }
}
