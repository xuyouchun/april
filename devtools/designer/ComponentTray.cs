/*
 *  April.Ide.Designer.dll
 *
 *  ComponentTray: the strip under the form that shows the components of the form (the nodes that have no face: a dialog, a timer), as the tray of Visual Studio does. Each one
 *  is an icon with its name; a click selects its node (the property editor shows it).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public class ComponentTray : Control
{
    private FormDesignerView __view;

    public ComponentTray(FormDesignerView view)
    {
        __view = view;
    }

    // The components that the tray shows: the ones of the form (the items of a menu are shown by the editor of the menu).
    private List<int> Shown()
    {
        List<int> list = new List<int>();
        LoadedForm? loaded = __view.Loaded;
        if (loaded == null)
            return list;

        for (int i = 0; i < loaded.ComponentNodes.Count; i++)
        {
            FormNode? parent = loaded.ComponentNodes[i].Parent;
            if (parent == null || parent.IsForm)
                list.Add(i);
        }

        return list;
    }

    public int Count => Shown().Count;

    public FormNode? NodeAt(int index)
    {
        LoadedForm? loaded = __view.Loaded;
        List<int> shown = Shown();
        return loaded == null || index < 0 || index >= shown.Count ? null : loaded.ComponentNodes[shown[index]];
    }

    public int ItemWidth => Theme.Px(88);
    public int PreferredHeight => Theme.Px(58);

    // The item at the x of the strip; -1: none.
    public int IndexAt(int x, int y)
    {
        if (x < 0 || y < 0 || y >= Height)
            return -1;

        int index = x / ItemWidth;
        return index < Count ? index : -1;
    }

    public override void OnMouseDown(MouseEvent e)
    {
        int at = IndexAt(e.X, e.Y);
        FormNode? node = NodeAt(at);
        if (e.Button == MouseButton.Left && node != null)
            __view.Select(node);
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Panel, 0, 0, Width, Height);
        g.DrawLine(new Pen(t.Border, 1), 0, 0, Width, 0, false);

        LoadedForm? loaded = __view.Loaded;
        if (loaded == null)
            return;

        FormNode? selected = __view.Selected;
        int w = ItemWidth, icon = t.Px(24);
        Font f = Font;
        List<int> shown = Shown();
        for (int s = 0; s < shown.Count; s++)
        {
            int i = shown[s];
            FormNode node = loaded.ComponentNodes[i];
            bool on = node == selected;
            int x = s * w;
            if (on)
                g.FillRectangle(t.Selection, x + 2, 3, w - 4, Height - 5);

            Color color = on ? t.SelectionText : t.Text;
            g.DrawImage(loaded.Components[i].GetIcon(icon, color), x + (w - icon) / 2, t.Px(6));

            string name = node.Name.Length > 0 ? node.Name : node.TypeName;
            while (name.Length > 1 && f.MeasureWidth(name) > w - t.Px(6))
                name = name.Substring(0, name.Length - 1);

            g.DrawString(name, f, color, x + (w - f.MeasureWidth(name)) / 2, t.Px(6) + icon + t.Px(4));
        }
    }
}
