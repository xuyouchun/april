/*
 *  System.Forms.dll
 *
 *  CheckedListBox: a ListBox that has a box before each row. A click on the box (or Space on the selected row) checks or unchecks the row; a click elsewhere on the row only selects
 *  it. In a form file the rows that are checked at the start are `checked: [0 2]`.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class CheckedListBox : ListBox
{
    public override IconKind DefaultIcon => IconKind.CtlCheckedListBox;

    private List<bool> __checks = new List<bool>();

    // A row was checked or unchecked (its index).
    public event Action<int> ItemCheck;

    public CheckedListBox() { }

    private void Fit()
    {
        while (__checks.Count < Count)
            __checks.Add(false);

        while (__checks.Count > Count)
            __checks.RemoveAt(__checks.Count - 1);
    }

    public override void Add(string item)
    {
        base.Add(item);
        Fit();
    }

    public override void Add(string item, IconKind icon)
    {
        base.Add(item, icon);
        Fit();
    }

    public override void Insert(int index, string item)
    {
        base.Insert(index, item);
        __checks.Insert(Math.Min(index, __checks.Count), false);
        Fit();
    }

    public override void RemoveAt(int index)
    {
        base.RemoveAt(index);
        if (index >= 0 && index < __checks.Count)
            __checks.RemoveAt(index);

        Fit();
    }

    public override void Clear()
    {
        base.Clear();
        __checks.Clear();
    }

    public bool GetItemChecked(int index) => index >= 0 && index < __checks.Count && __checks[index];

    public void SetItemChecked(int index, bool value)
    {
        Fit();
        if (index < 0 || index >= __checks.Count || __checks[index] == value)
            return;

        __checks[index] = value;
        Invalidate();
        if (ItemCheck != null)
            ItemCheck(index);
    }

    // The indexes of the rows that are checked.
    public List<int> CheckedIndices
    {
        get
        {
            List<int> list = new List<int>();
            for (int i = 0; i < __checks.Count; i++)
                if (__checks[i])
                    list.Add(i);

            return list;
        }
    }

    public int CheckedCount => CheckedIndices.Count;

    private int BoxSize => Math.Max(10, Theme.Px(14));

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        // the row as a list box draws it, moved to the right of the box
        Theme t = Theme;
        int box = BoxSize;
        int lead = box + t.Px(8);
        base.DrawRow(g, index, new Rectangle(r.X + lead, r.Y, Math.Max(0, r.Width - lead), r.Height));

        int bx = r.X + t.Px(6), by = r.Y + (r.Height - box) / 2;
        bool on = GetItemChecked(index);
        g.FillRectangle(Enabled ? t.Field : t.Panel, bx, by, box, box);
        g.DrawRectangle(new Pen(on ? t.Accent : t.Border, Math.Max(1, t.BorderWidth)), bx, by, box - 1, box - 1);
        if (on)
        {
            Pen tick = new Pen(t.Accent, Math.Max(2, t.Px(2)));
            int a = Math.Max(2, box / 5);
            g.DrawLine(tick, bx + a, by + box / 2, bx + box / 2 - 1, by + box - a - 2, true);
            g.DrawLine(tick, bx + box / 2 - 1, by + box - a - 2, bx + box - a, by + a + 1, true);
        }
    }

    public override void OnMouseDown(MouseEvent e)
    {
        int row = RowAt(e.Y);
        if (e.Button == MouseButton.Left && row >= 0 && e.X < BoxSize + Theme.Px(10))
        {
            SelectedIndex = row;
            SetItemChecked(row, !GetItemChecked(row));
            return;
        }

        base.OnMouseDown(e);
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Space && SelectedIndex >= 0)
        {
            SetItemChecked(SelectedIndex, !GetItemChecked(SelectedIndex));
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }
}
