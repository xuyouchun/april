/*
 *  System.Forms.dll
 *
 *  Grid: puts its children in the cells of rows and columns. A row or a column is Auto (the size of the biggest content of it), Pixel (a number of pixels) or
 *  Star (a share of what is left, by the weight). A child is in the cell of its GridRow and GridColumn and takes GridRowSpan rows and GridColumnSpan columns
 *  (the Margin of the child is the space around it in the cells); it fills them.
 *
 *      Grid grid = new Grid();
 *      grid.Columns = "auto *";            // the label, and the box that takes the rest
 *      grid.Rows = "auto auto *";
 *      label.GridRow = 0; box.GridRow = 0; box.GridColumn = 1;
 *
 *  The children that are in a row or a column that the lists do not have make a track of their own: * when the grid has no list of that kind, else auto.
 */

using System;
using System.Collections;
using System.Drawing;

public class Grid : Panel
{
    public override IconKind DefaultIcon => IconKind.CtlGrid;

    private List<GridLength> __rows = new List<GridLength>();
    private List<GridLength> __columns = new List<GridLength>();
    private int __spacing = -1;           // -1: the one of the theme

    [Property("The space between the children, in pixels.", Category = "Layout")]
    public int Spacing
    {
        get => __spacing >= 0 ? __spacing : Theme.Spacing;
        set { __spacing = value; RequestLayout(); }
    }

    public int RowCount => __rows.Count;
    public int ColumnCount => __columns.Count;

    public void AddRow(GridLength length) { __rows.Add(length); RequestLayout(); }
    public void AddColumn(GridLength length) { __columns.Add(length); RequestLayout(); }

    public void ClearRows() { __rows.Clear(); RequestLayout(); }
    public void ClearColumns() { __columns.Clear(); RequestLayout(); }

    // The rows as a text: "auto 40 *" (a list of lengths separated by spaces or commas); a text that has a wrong length is refused (ArgumentException).
    [Property("The heights of the rows of the grid: auto, a number of pixels, or * (a share of what is left), separated by spaces.", Category = "Layout")]
    public string Rows
    {
        get => Join(__rows);
        set { __rows = Split(value); RequestLayout(); }
    }

    [Property("The widths of the columns of the grid: auto, a number of pixels, or * (a share of what is left), separated by spaces.", Category = "Layout")]
    public string Columns
    {
        get => Join(__columns);
        set { __columns = Split(value); RequestLayout(); }
    }

    private static string Join(List<GridLength> list)
    {
        string text = "";
        for (int i = 0; i < list.Count; i++)
            text += (i > 0 ? " " : "") + list[i].ToString();

        return text;
    }

    private static List<GridLength> Split(string text)
    {
        List<GridLength> list = new List<GridLength>();
        string[] parts = text.Split(new char[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            GridLength length;
            if (!GridLength.TryParse(parts[i], out length))
                throw new ArgumentException("not a length of a grid: '" + parts[i] + "'");

            list.Add(length);
        }

        return list;
    }

    // The tracks of a direction: the lists, and the ones that the children need more.
    private List<GridLength> Tracks(bool rows)
    {
        List<GridLength> defined = rows ? __rows : __columns;
        int needed = 0;
        for (int i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (!c.Visible)
                continue;

            int end = rows ? c.GridRow + c.GridRowSpan : c.GridColumn + c.GridColumnSpan;
            needed = Math.Max(needed, end);
        }

        List<GridLength> tracks = new List<GridLength>();
        tracks.AddRange(defined);
        GridLength extra = defined.Count == 0 ? GridLength.Star(1) : GridLength.Auto;
        while (tracks.Count < needed)
            tracks.Add(extra);

        if (tracks.Count == 0)
            tracks.Add(extra);

        return tracks;
    }

    // The sizes of the tracks of a direction for the room that there is (the space between the tracks is out of it); measure: the room is not known, the
    // stars have what their content needs.
    private int[] Sizes(bool rows, List<GridLength> tracks, int room, bool measure)
    {
        int count = tracks.Count;
        int[] size = new int[count];
        int[] weight = new int[count];

        for (int t = 0; t < count; t++)
        {
            if (tracks[t].Unit == GridUnit.Pixel)
                size[t] = tracks[t].Value;
            else if (tracks[t].Unit == GridUnit.Star)
                weight[t] = tracks[t].Value;
        }

        // What the content wants, first of the children that take one track, then of those that take more.
        int[] want = new int[count];
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (!c.Visible)
                continue;

            int first = rows ? c.GridRow : c.GridColumn;
            int span = rows ? c.GridRowSpan : c.GridColumnSpan;
            if ((span == 1) != (pass == 0))
                continue;

            Size pref = c.GetPreferredSize();
            Thickness m = c.Margin;
            int need = rows ? pref.Height + m.Vertical : pref.Width + m.Horizontal;

            if (span == 1)
            {
                want[first] = Math.Max(want[first], need);
                continue;
            }

            // A child over more tracks: what the tracks have is taken off, and the rest goes to the last of them that follows its content.
            int have = (span - 1) * Spacing, last = -1;
            for (int t = first; t < first + span; t++)
            {
                int current = tracks[t].Unit == GridUnit.Pixel ? size[t] : want[t];
                have += current;
                if (tracks[t].Unit != GridUnit.Pixel)
                    last = t;
            }

            if (last >= 0 && need > have)
                want[last] += need - have;
        }

        int fixedSum = 0, totalWeight = 0;
        for (int t = 0; t < count; t++)
        {
            if (tracks[t].Unit == GridUnit.Auto)
                size[t] = want[t];

            if (tracks[t].Unit != GridUnit.Star)
                fixedSum += size[t];
            else
                totalWeight += weight[t];
        }

        if (totalWeight == 0)
            return size;

        if (measure)
        {
            // The weight that makes the biggest of the contents fit, for all the stars.
            int unit = 0;
            for (int t = 0; t < count; t++)
                if (weight[t] > 0)
                    unit = Math.Max(unit, (want[t] + weight[t] - 1) / weight[t]);

            for (int t = 0; t < count; t++)
                if (weight[t] > 0)
                    size[t] = unit * weight[t];

            return size;
        }

        // The stars share what is left; the rounding goes to the next one, so the sum is exact.
        int left = Math.Max(0, room - fixedSum), given = 0, acc = 0;
        for (int t = 0; t < count; t++)
        {
            if (weight[t] == 0)
                continue;

            acc += weight[t];
            int upTo = (int)((long)left * acc / totalWeight);
            size[t] = upTo - given;
            given = upTo;
        }

        return size;
    }

    public override void LayoutChildren()
    {
        Rectangle area = ContentRectangle;
        List<GridLength> rowTracks = Tracks(true), columnTracks = Tracks(false);
        int gap = Spacing;

        int[] rowSize = Sizes(true, rowTracks, area.Height - (rowTracks.Count - 1) * gap, false);
        int[] columnSize = Sizes(false, columnTracks, area.Width - (columnTracks.Count - 1) * gap, false);

        int[] rowPos = new int[rowTracks.Count], columnPos = new int[columnTracks.Count];
        int pos = area.Y;
        for (int t = 0; t < rowPos.Length; t++) { rowPos[t] = pos; pos += rowSize[t] + gap; }
        pos = area.X;
        for (int t = 0; t < columnPos.Length; t++) { columnPos[t] = pos; pos += columnSize[t] + gap; }

        for (int i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (!c.Visible)
                continue;

            int r = c.GridRow, r2 = Math.Min(r + c.GridRowSpan, rowSize.Length) - 1;
            int k = c.GridColumn, k2 = Math.Min(k + c.GridColumnSpan, columnSize.Length) - 1;
            Thickness m = c.Margin;

            int x = columnPos[k], y = rowPos[r];
            int w = columnPos[k2] + columnSize[k2] - x, h = rowPos[r2] + rowSize[r2] - y;
            c.SetBounds(x + m.Left, y + m.Top, w - m.Horizontal, h - m.Vertical);
        }
    }

    public override Size GetPreferredSize()
    {
        List<GridLength> rowTracks = Tracks(true), columnTracks = Tracks(false);
        int[] rowSize = Sizes(true, rowTracks, 0, true), columnSize = Sizes(false, columnTracks, 0, true);

        int width = (columnSize.Length - 1) * Spacing, height = (rowSize.Length - 1) * Spacing;
        for (int t = 0; t < columnSize.Length; t++) width += columnSize[t];
        for (int t = 0; t < rowSize.Length; t++) height += rowSize[t];

        Thickness pad = Padding;
        return new Size(width + pad.Horizontal, height + pad.Vertical);
    }
}
