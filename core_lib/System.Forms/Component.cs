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
            parent.Controls.Add(control);
        else if (bar != null && window != null)
            window.MenuBar = bar;
        else
            parent.Components.Add(child);
    }

    // The items of a menu are the children of a menu bar, of a context menu or of another item.
    public static void Place(Component parent, Component child)
    {
        MenuItem? item = child as MenuItem;
        if (item == null)
            return;

        MenuBar? bar = parent as MenuBar;
        ContextMenu? menu = parent as ContextMenu;
        MenuItem? above = parent as MenuItem;
        if (bar != null)
            bar.Add(item);
        else if (menu != null)
            menu.Add(item);
        else if (above != null)
            above.Add(item);
    }
}
