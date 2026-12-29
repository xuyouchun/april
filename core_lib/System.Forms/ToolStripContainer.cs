/*
 *  System.Forms.dll
 *
 *  ToolStripContainer: a panel for the tool strips of a window. A ToolStrip in it that is docked at an edge (Dock = Top, Bottom, Left or Right) sits at that edge of the container,
 *  and the drag of its grip (ToolStrip.Draggable) goes to the edges of the container; what is docked with Fill is the content in the middle. It is a Panel that knows its icon
 *  and lets the strips know where their edges are: the docking itself is the one of every control.
 */

using System;
using System.Collections;
using System.Drawing;

public class ToolStripContainer : Panel
{
    public override IconKind DefaultIcon => IconKind.CtlToolStripContainer;

    public ToolStripContainer()
    {
        Border = false;
    }

    // The strips that are docked in the container.
    public int StripCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Controls.Count; i++)
                if (Controls[i] is ToolStrip)
                    n++;

            return n;
        }
    }

    // The strips at an edge are put in rows (a row is a column at a side), one after the other while they fit, then the next row; the rows of the top come from the top, the
    // ones of the bottom from the bottom, the sides take what is between. What is docked with Fill gets the rest.
    public override void LayoutChildren()
    {
        Rectangle rest = ContentRectangle;
        System.Forms.Dock[] edges = new System.Forms.Dock[] { System.Forms.Dock.Top, System.Forms.Dock.Bottom, System.Forms.Dock.Left, System.Forms.Dock.Right };
        for (int e = 0; e < edges.Length; e++)
        {
            System.Forms.Dock edge = edges[e];
            bool side = edge == System.Forms.Dock.Left || edge == System.Forms.Dock.Right;
            int along = side ? rest.Height : rest.Width;

            // the rows: the strips, their lengths and the thickness of each row
            List<List<Control>> rows = new List<List<Control>>();
            List<List<int>> lengths = new List<List<int>>();
            List<int> thicks = new List<int>();
            int position = 0;
            for (int i = 0; i < Controls.Count; i++)
            {
                Control c = Controls[i];
                if (!c.Visible || c.Dock != edge)
                    continue;

                Size pref = c.GetPreferredSize();
                ToolStrip? strip = c as ToolStrip;
                int thick = side ? pref.Width : pref.Height;
                int length = Math.Min(strip != null ? strip.ContentLength : (side ? pref.Height : pref.Width), along);
                if (rows.Count == 0 || position + length > along)
                {
                    rows.Add(new List<Control>());
                    lengths.Add(new List<int>());
                    thicks.Add(0);
                    position = 0;
                }

                int row = rows.Count - 1;
                rows[row].Add(c);
                lengths[row].Add(length);
                thicks[row] = Math.Max(thicks[row], thick);
                position += length;
            }

            int used = 0;
            for (int row = 0; row < rows.Count; row++)
            {
                int thick = thicks[row];
                int at = 0;
                for (int k = 0; k < rows[row].Count; k++)
                {
                    int length = lengths[row][k];
                    switch (edge)
                    {
                        case System.Forms.Dock.Top: rows[row][k].SetBounds(rest.X + at, rest.Y + used, length, thick); break;
                        case System.Forms.Dock.Bottom: rows[row][k].SetBounds(rest.X + at, rest.Y + rest.Height - used - thick, length, thick); break;
                        case System.Forms.Dock.Left: rows[row][k].SetBounds(rest.X + used, rest.Y + at, thick, length); break;
                        default: rows[row][k].SetBounds(rest.X + rest.Width - used - thick, rest.Y + at, thick, length); break;
                    }

                    at += length;
                }

                used += thick;
            }

            used = Math.Min(used, side ? rest.Width : rest.Height);
            switch (edge)
            {
                case System.Forms.Dock.Top: rest = new Rectangle(rest.X, rest.Y + used, rest.Width, rest.Height - used); break;
                case System.Forms.Dock.Bottom: rest = new Rectangle(rest.X, rest.Y, rest.Width, rest.Height - used); break;
                case System.Forms.Dock.Left: rest = new Rectangle(rest.X + used, rest.Y, rest.Width - used, rest.Height); break;
                default: rest = new Rectangle(rest.X, rest.Y, rest.Width - used, rest.Height); break;
            }
        }

        for (int i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (c.Visible && c.Dock == System.Forms.Dock.Fill)
                c.SetBounds(rest.X, rest.Y, rest.Width, rest.Height);
        }
    }

    // A strip is made draggable when it is put in the container: the container is made for that.
    public override void OnChildrenChanged()
    {
        for (int i = 0; i < Controls.Count; i++)
        {
            ToolStrip? strip = Controls[i] as ToolStrip;
            if (strip != null)
                strip.Draggable = true;
        }

        base.OnChildrenChanged();
    }
}
