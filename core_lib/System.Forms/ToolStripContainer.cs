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
