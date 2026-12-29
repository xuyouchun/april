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

    private MenuInput __box = new MenuInput();
    private List<int>? __renamePath;

    public ComponentTray(FormDesignerView view)
    {
        __view = view;
        Focusable = true;
        __box.Flat = false;
        __box.Visible = false;
        Controls.Add(__box);
        __box.EnterPressed += CommitRename;
        __box.LostFocus += CommitRename;
        __box.Cancelled += CancelRename;

        // the menu of the right button on a component: the node under the pointer was selected by the press
        ContextMenu menu = new ContextMenu();
        menu.Add("Rename", () => { __view.Rename(); });
        menu.Add("Delete", () => { __view.DeleteSelected(); });
        menu.Add("View Code", () => { __view.ViewCode(); });
        ContextMenu = menu;
    }

    public bool IsRenaming => __renamePath != null;

    public TextBox RenameBox => __box;

    // The index of the node in the strip; -1: it is not shown.
    public int IndexOf(FormNode node)
    {
        int count = Count;
        for (int i = 0; i < count; i++)
            if (NodeAt(i) == node)
                return i;

        return -1;
    }

    // The name of the component is typed in its place, under its icon (F2, and Rename of its menu).
    public void BeginRename(FormNode node)
    {
        int index = IndexOf(node);
        List<int>? path = __view.PathTo(node);
        if (index < 0 || path == null)
            return;

        Theme t = Theme;
        int w = ItemWidth;
        __renamePath = path;
        __box.Text = node.Name;
        __box.SetBounds(index * w + 2, Math.Max(0, Height - t.Px(26)), w - 4, t.Px(24));
        __box.Visible = true;
        Window? win = Window;
        if (win != null)
            win.SetFocus(__box);

        __box.SelectAll();
    }

    private void EndRename()
    {
        __renamePath = null;
        __box.Visible = false;
        Window? win = Window;
        if (win != null && win.FocusedControl == __box)
            win.SetFocus(this);
    }

    public void CancelRename()
    {
        if (__renamePath != null)
            EndRename();
    }

    public void CommitRename()
    {
        List<int>? path = __renamePath;
        if (path == null)
            return;

        string name = __box.Text.Trim();
        EndRename();
        FormNode? node = __view.NodeByPath(path);
        if (node != null)
            __view.TryRename(node, name);
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.F2)
        {
            __view.Rename();
            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
        {
            __view.DeleteSelected();
            e.Handled = true;
        }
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
        if ((e.Button == MouseButton.Left || e.Button == MouseButton.Right) && node != null)
        {
            __view.Select(node);
            Window? win = Window;
            if (win != null && !IsRenaming)
                win.SetFocus(this);
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        bool dark = t.Window.R < 128;
        g.FillRectangle(__view.GroundColor, 0, 0, Width, Height);
        g.DrawLine(new Pen(dark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(120, 123, 130), 1), 0, 0, Width, 0, false);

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
