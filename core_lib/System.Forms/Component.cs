/*
 *  System.Forms.dll
 *
 *  Component: the base of what a form is made of and a designer shows: the controls (that have a face) and the components (that have none: the dialogs, the timers). It has a
 *  Name (the name of the variable that the form file makes for it: `Button ok (...)` is `ok`), a Tag, and Dispose.
 *
 *  FormBuilder.Place is what the code of a form file calls to put a node in its parent: a control goes to the Controls of the parent, a component to its Components.
 */

using System;
using System.Collections;
using System.Drawing;

public class Component : IDisposable
{
    private string __name = "";
    private bool __disposed;

    // The value that the program keeps with the component.
    [Property("A value that the program keeps with the control.", Category = "Behavior")]
    public object? Tag;

    // Raised when the component is disposed.
    public event Action Disposed;

    // The name of the component in its form: the one of its variable. It is set by the code that the form file makes.
    public string Name
    {
        get => __name;
        set => __name = value == null ? "" : value;
    }

    public bool IsDisposed => __disposed;

    // The icon of the kind of component (a toolbox and a tray of a designer show it).
    public virtual IconKind DefaultIcon => IconKind.CmpGeneric;

    public virtual Bitmap GetIcon(int size, Color color)
    {
        return Icons.Get(DefaultIcon, size, color);
    }

    public void Dispose()
    {
        if (__disposed)
            return;

        __disposed = true;
        OnDispose();
        if (Disposed != null)
            Disposed();
    }

    // What the component frees when it is disposed (a timer stops).
    protected virtual void OnDispose()
    {
    }
}

public static class FormBuilder
{
    // Puts a node of a form file in its parent: a control is a child of the parent control, a component belongs to it (parent.Components).
    public static void Place(Control parent, Component child)
    {
        Control? control = child as Control;
        MenuBar? bar = child as MenuBar;
        Window? window = parent as Window;
        if (control != null)
        {
            parent.Controls.Add(control);
            return;
        }

        if (bar != null && window != null)
        {
            window.MenuBar = bar;
            return;
        }

        // the parts that a control is made of are given to it, as the designer does
        ToolItem? tool = child as ToolItem;
        ToolStrip? strip = parent as ToolStrip;
        DataGridColumn? gridColumn = child as DataGridColumn;
        DataGrid? grid = parent as DataGrid;
        ChartSeries? series = child as ChartSeries;
        Chart? chart = parent as Chart;
        TreeNode? node = child as TreeNode;
        TreeView? tree = parent as TreeView;
        ListViewColumn? listColumn = child as ListViewColumn;
        ListView? list = parent as ListView;
        StatusSection? section = child as StatusSection;
        StatusBar? status = parent as StatusBar;
        if (tool != null && strip != null)
            strip.Add(tool);
        else if (gridColumn != null && grid != null)
            grid.AddColumn(gridColumn);
        else if (series != null && chart != null)
            chart.AddSeries(series);
        else if (node != null && tree != null)
            tree.Nodes.Add(node);
        else if (listColumn != null && list != null)
            list.AddColumn(listColumn);
        else if (section != null && status != null)
        {
            // the first part that is listed takes the place of the one that the bar has
            bool first = true;
            for (int i = 0; i < parent.Components.Count; i++)
                if (parent.Components[i] is StatusSection)
                    first = false;

            if (first)
                status.ClearSections();

            status.AddSection(section.Text, section.Width);
        }

        parent.Components.Add(child);
    }

    // The items of a menu are the children of a menu bar, of a context menu or of another item.
    public static void Place(Component parent, Component child)
    {
        TreeNode? treeChild = child as TreeNode;
        TreeNode? treeParent = parent as TreeNode;
        if (treeChild != null && treeParent != null)
        {
            treeParent.Add(treeChild);
            return;
        }

        MenuItem? item = child as MenuItem;
        if (item == null)
            return;

        MenuBar? bar = parent as MenuBar;
        ContextMenu? menu = parent as ContextMenu;
        MenuItem? above = parent as MenuItem;
        ToolItem? tool = parent as ToolItem;
        if (bar != null)
            bar.Add(item);
        else if (menu != null)
            menu.Add(item);
        else if (above != null)
            above.Add(item);
        else if (tool != null)
        {
            // the items of a tool item are its drop-down menu
            if (tool.DropDown == null)
                tool.DropDown = new ContextMenu();

            tool.DropDown.Add(item);
        }
    }
}
