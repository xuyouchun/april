/*
 *  System.Forms.dll
 *
 *  ComboBox: a field that shows the chosen item, and a list of the items that drops down (a Popup with a ListBox). Keys: Up and Down choose, Alt+Down or F4 or
 *  Space open the list, Enter takes the item of the list, Escape closes it.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class ComboBox : Control
{
    public override IconKind DefaultIcon => IconKind.CtlComboBox;

    private ListBox __list;
    private Popup __popup;
    private int __selected = -1;
    private bool __hover;
    private int __maxRows = 8;

    public event Action SelectionChanged;

    // Only the text, without the button and the frame, until the pointer or the focus is on the list (the values of a list of properties).
    public bool Flat;

    public ComboBox()
    {
        Focusable = true;

        __list = new ListBox();
        __list.Border = false;
        __list.HotTrack = true;
        __list.Focusable = false;
        __list.ItemActivated += ListActivated;

        __popup = new Popup();
        __popup.Controls.Add(__list);
        __popup.Closed += PopupClosed;
    }

    // The items are objects; the list shows their text (ToString). The editor of the strings gives strings.
    private List<Object> __objects = new List<Object>();

    private static string TextOfItem(Object? item) => item == null ? "" : "" + item;

    // A text is taken as it is (a text that was just made, as "a" + b, is not boxed on the way).
    public void Add(string item) { string text = item; __objects.Add(text); __list.Add(text); Invalidate(); }

    public void Add(Object item) { __objects.Add(item); __list.Add(TextOfItem(item)); Invalidate(); }
    public void Insert(int index, Object item) { __objects.Insert(index, item); __list.Insert(index, TextOfItem(item)); Invalidate(); }

    public void RemoveAt(int index)
    {
        __objects.RemoveAt(index);
        __list.RemoveAt(index);
        if (__selected >= __list.Count)
            __selected = __list.Count - 1;

        Invalidate();
    }

    public void Clear() { __objects.Clear(); __list.Clear(); __selected = -1; Invalidate(); }

    // The text of an item.
    public string TextAt(int index) => __list[index];

    // The height is the one of the text and the frame; it is not changed (the designer keeps it too).
    public override int FixedHeight => Flat ? 0 : Font.Height + 2 * Theme.Px(6);
    public int Count => __list.Count;
    public Object this[int index] => __objects[index];

    public int MaxDropDownRows
    {
        get => __maxRows;
        set { __maxRows = Math.Max(1, value); }
    }

    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= __list.Count ? -1 : value;
            if (v != __selected)
            {
                __selected = v;
                Invalidate();
                if (SelectionChanged != null)
                    SelectionChanged();
            }
        }
    }

    public Object? SelectedItem => __selected >= 0 ? __objects[__selected] : null;

    // The text of the chosen item.
    public string? SelectedText => __selected >= 0 ? __list[__selected] : null;

    public bool IsDroppedDown => __popup.IsOpen;

    public void DropDown()
    {
        if (__popup.IsOpen || __list.Count == 0 || Window == null)
            return;

        int rows = Math.Min(__list.Count, __maxRows);
        int rowHeight = Font.Height + 2 * Theme.Px(2);
        int w = Math.Max(Width, TextWidth() + 2 * Theme.Px(8));
        int h = rows * rowHeight + 2 * Theme.BorderWidth;

        __list.RowHeight = rowHeight;

        __list.SelectedIndex = __selected;
        __popup.ShowBelow(this, w, h);
        __list.SetBounds(Theme.BorderWidth, Theme.BorderWidth, w - 2 * Theme.BorderWidth, h - 2 * Theme.BorderWidth);
        Invalidate();
    }

    public void CloseDropDown()
    {
        __popup.Close();
    }

    private void PopupClosed()
    {
        Invalidate();
    }

    private void ListActivated()
    {
        SelectedIndex = __list.SelectedIndex;
        __popup.Close();
    }

    private int TextWidth()
    {
        int w = 0;
        for (int i = 0; i < __list.Count; i++)
            w = Math.Max(w, Font.MeasureWidth(__list[i]));

        return w;
    }

    public override Size GetPreferredSize()
    {
        int w = TextWidth();
        Theme t = Theme;
        return new Size(Math.Max(t.Px(100), w + 2 * t.Px(8) + t.Px(22)), Font.Height + 2 * t.Px(6));
    }

    public override void OnMouseEnter() { __hover = true; Invalidate(); }
    public override void OnMouseLeave() { __hover = false; Invalidate(); }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            if (__popup.IsOpen)
                CloseDropDown();
            else
                DropDown();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (__popup.IsOpen)
        {
            if (e.Key == Key.Enter)
            {
                ListActivated();
                e.Handled = true;
            }
            else if (e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.PageUp || e.Key == Key.PageDown || e.Key == Key.Home || e.Key == Key.End)
            {
                __list.OnKeyDown(e);
            }

            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                if ((e.Modifiers & Modifiers.Alt) != 0)
                    DropDown();
                else
                    SelectedIndex = Math.Min(__list.Count - 1, __selected + 1);
                break;
            case Key.Up: SelectedIndex = Math.Max(0, __selected - 1); break;
            case Key.F4:
            case Key.Space: DropDown(); break;
            default:
                return;
        }

        e.Handled = true;
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        bool open = __popup.IsOpen;
        // A flat list shows only its text until the pointer or the focus is on it.
        bool flat = Flat && !__hover && !Focused && !open;
        if (flat)
            g.FillRectangle(t.Window, 0, 0, Width, Height);
        else
        {
            g.FillRoundedRectangle(Enabled ? (__hover ? t.ButtonHover : t.ButtonFace) : t.ButtonDisabled, 0, 0, Width, Height, t.Radius);
            g.DrawRoundedRectangle(new Pen(Focused || open ? t.BorderFocus : t.ButtonBorder, t.BorderWidth), 0.5f, 0.5f, Width - 1, Height - 1, t.Radius);
        }

        Font f = Font;
        string? s = SelectedText;
        if (s != null)
            g.DrawString(s, f, Enabled ? ForeColor : t.TextDisabled, t.Px(8), (Height - f.Height) / 2);

        if (flat)
            return;

        // The arrow.
        int size = Math.Max(4, t.Px(5));
        int cx = Width - t.Px(14), cy = Height / 2;
        Pen pen = new Pen(Enabled ? t.Text : t.TextDisabled, Math.Max(1, t.Px(1)));
        g.DrawLine(pen, cx - size, cy - size / 2, cx, cy + size / 2, true);
        g.DrawLine(pen, cx, cy + size / 2, cx + size, cy - size / 2, true);
    }
}
