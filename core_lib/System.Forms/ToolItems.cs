/*
 *  System.Forms.dll
 *
 *  The items of a tool strip (namespace System.Forms.ToolItems): each kind of item is a class that derives from ToolItem, which measures, draws and does the click of itself
 *  (ToolStrip only asks it), so a program makes an item of another look or behavior by deriving from one of them.
 *
 *    ToolButton            a button (an icon, a text, a tip, an action)
 *    ToolSplitButton       a button with an arrow: the button does its action, the arrow opens the menu (DropDown)
 *    ToolDropDownButton    a button that opens its menu (DropDown) whatever place of it is clicked
 *    ToolLabel             a text
 *    ToolSeparator         a line between the groups of items
 *    ToolComboBox, ToolTextBox, ToolProgressBar    a control that is in the strip
 *
 *  A form file names the class (`ToolSplitButton open (icon: Open) { MenuItem recent (text: "Recent") }`); the items of the node are the menu of the button.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

namespace ToolItems;

public class ToolButton : ToolItem
{
    public ToolButton()
    {
    }

    public ToolButton(IconKind icon, string tip) : base(icon, tip)
    {
    }

    public ToolButton(IconKind icon, string tip, Action click) : base(icon, tip)
    {
        Click += click;
    }

    public override ToolItemKind Kind => ToolItemKind.Button;
}

// The base of the buttons that have a menu: it is shown under the button.
public abstract class ToolMenuButton : ToolItem
{
    // The menu of the button (made when the first item is put in it); none by default.
    public ContextMenu? DropDown;

    protected ToolMenuButton()
    {
    }

    protected ToolMenuButton(IconKind icon, string tip) : base(icon, tip)
    {
    }

    public override bool HasArrow => true;

    // The items of a form file are the menu of the button.
    public ContextMenu Menu
    {
        get
        {
            if (DropDown == null)
                DropDown = new ContextMenu();

            return DropDown;
        }
    }

    // The menu is shown under the item.
    protected void ShowMenu(ToolStrip strip, Rectangle r)
    {
        if (DropDown != null)
            DropDown.Show(strip, r.X, r.Y + r.Height);
    }
}

public class ToolSplitButton : ToolMenuButton
{
    public ToolSplitButton()
    {
    }

    public ToolSplitButton(IconKind icon, string tip) : base(icon, tip)
    {
    }

    public override ToolItemKind Kind => ToolItemKind.SplitButton;

    // The arrow opens the menu; the rest of the item is the action.
    public override void Release(ToolStrip strip, Rectangle r, bool onArrow, bool arrowPressed)
    {
        if (onArrow && arrowPressed)
            ShowMenu(strip, r);
        else
            base.Release(strip, r, onArrow, arrowPressed);
    }
}

public class ToolDropDownButton : ToolMenuButton
{
    public ToolDropDownButton()
    {
    }

    public ToolDropDownButton(IconKind icon, string tip) : base(icon, tip)
    {
    }

    public override ToolItemKind Kind => ToolItemKind.DropDownButton;

    // All of it opens the menu.
    public override void Release(ToolStrip strip, Rectangle r, bool onArrow, bool arrowPressed)
    {
        ShowMenu(strip, r);
    }
}

public class ToolLabel : ToolItem
{
    public ToolLabel()
    {
    }

    public ToolLabel(string text)
    {
        Text = text;
    }

    public override ToolItemKind Kind => ToolItemKind.Label;
    public override bool Interactive => false;
    public override string ShownText => Text;

    public override int Measure(ToolStrip strip)
    {
        return Text.Length == 0 ? strip.Theme.Px(24) : strip.Font.MeasureWidth(Text) + 2 * strip.Theme.Px(6);
    }

    public override void Paint(ToolStrip strip, Graphics g, Rectangle r, bool hover, bool pressed)
    {
        Theme t = strip.Theme;
        g.DrawString(Text, strip.Font, Enabled ? t.Text : t.TextDisabled, r.X + t.Px(6), r.Y + (r.Height - strip.Font.Height) / 2);
    }
}

public class ToolSeparator : ToolItem
{
    public ToolSeparator()
    {
    }

    public override ToolItemKind Kind => ToolItemKind.Separator;
    public override bool IsSeparator => true;
    public override bool Interactive => false;

    public override int Measure(ToolStrip strip) => strip.SeparatorWidth;

    public override void Paint(ToolStrip strip, Graphics g, Rectangle r, bool hover, bool pressed)
    {
        Theme t = strip.Theme;
        if (strip.Vertical)
            g.FillRectangle(t.Border, r.X, r.Y + r.Height / 2, r.Width, Math.Max(1, t.BorderWidth));
        else
            g.FillRectangle(t.Border, r.X + r.Width / 2, r.Y + t.Px(4), Math.Max(1, t.BorderWidth), r.Height - 2 * t.Px(4));
    }
}

// The base of the items that are a control of the strip (the control is made when it is asked for the first time).
public abstract class ToolHostItem : ToolItem
{
    private Control? __host;
    private int __width;

    // The control that is made for the item.
    protected abstract Control CreateHost();

    // The width that the item has when Width is 0.
    protected virtual int DefaultWidth => 100;

    [Property("The width of the control in the strip, in pixels (0: the usual one).", Category = "Layout", Default = 0)]
    public int Width
    {
        get => __width;
        set { __width = value; Relayout(); }
    }

    public override bool IsHosted => true;
    public override bool Interactive => false;

    public override Control? HostControl
    {
        get
        {
            if (__host == null)
                __host = CreateHost();

            return __host;
        }
    }

    public override int Measure(ToolStrip strip) => __width > 0 ? __width : strip.Theme.Px(DefaultWidth);

    // The control draws itself.
    public override void Paint(ToolStrip strip, Graphics g, Rectangle r, bool hover, bool pressed)
    {
    }
}

public class ToolComboBox : ToolHostItem
{
    public override ToolItemKind Kind => ToolItemKind.ComboBox;
    protected override int DefaultWidth => 120;
    protected override Control CreateHost() => new ComboBox();

    // The control of the strip.
    public ComboBox ComboBox => (ComboBox)HostControl!;

    // The items of the list (the ones of the combo box).
    public void Add(Object item) { ComboBox.Add(item); }
    public void Clear() { ComboBox.Clear(); }
    public int Count => ComboBox.Count;
    public Object this[int index] => ComboBox[index];
    public string TextAt(int index) => ComboBox.TextAt(index);
}

public class ToolTextBox : ToolHostItem
{
    public override ToolItemKind Kind => ToolItemKind.TextBox;
    protected override Control CreateHost() => new TextBox();

    public TextBox TextBox => (TextBox)HostControl!;
}

public class ToolProgressBar : ToolHostItem
{
    public override ToolItemKind Kind => ToolItemKind.ProgressBar;
    protected override Control CreateHost() => new ProgressBar();

    public ProgressBar ProgressBar => (ProgressBar)HostControl!;
}
