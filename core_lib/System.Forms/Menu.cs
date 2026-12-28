/*
 *  System.Forms.dll
 *
 *  MenuBar and MenuItem: the menu bar of a window is the one of the system (Window.MenuBar). The items form a tree; an item with items is a submenu. The shortcut of an item (a key and
 *  the modifiers) is shown in the menu and is handled by the window when the focused control did not use the key. When something changes the window sends the menu again.
 */

using System;
using System.Collections;
using System.Text;
using System.Forms.Platform;

public class MenuItem : Component
{
    private List<MenuItem> __items = new List<MenuItem>();
    private MenuItem? __parent;
    private MenuBar? __bar;
    private string __text;
    private bool __enabled = true, __checked, __separator, __checkOnClick;
    private Key __key = Key.None;
    private Modifiers __mods = Modifiers.None;
    private int __icon = -1;

    public event Action Click;

    // An item that a form file makes (`MenuItem open (text: "&Open")`): the properties are given after.
    public MenuItem()
    {
        __text = "";
    }

    public MenuItem(string text)
    {
        __text = text;
        if (text == "-")
            __separator = true;
    }

    public MenuItem(string text, Action click) : this(text)
    {
        Click += click;
    }

    // A line between groups of items.
    public static MenuItem Separator()
    {
        MenuItem item = new MenuItem("");
        item.__separator = true;
        return item;
    }

    // The text; & marks the letter that the keys of the system select.
    [Property("The text associated with the control.", Category = "Appearance")]
    public string Text
    {
        get => __text;
        set
        {
            __text = value;
            if (value == "-")
                __separator = true;

            Changed();
        }
    }

    public bool IsSeparator => __separator;

    // The icon that a context menu shows before the text (the menu bar of the system has none).
    public bool HasIcon => __icon >= 0;

    [Property("The icon that is shown before the text of the item.", Category = "Appearance")]
    public IconKind Icon
    {
        get => (IconKind)__icon;
        set { __icon = (int)value; Changed(); }
    }

    [Property("Whether the item can be chosen.", Category = "Behavior", Default = true)]
    public bool Enabled
    {
        get => __enabled;
        set { if (__enabled != value) { __enabled = value; Changed(); } }
    }

    [Property("Whether the box is checked.", Category = "Behavior", Default = false)]
    public bool Checked
    {
        get => __checked;
        set { if (__checked != value) { __checked = value; Changed(); } }
    }

    // A click changes Checked.
    [Property("Whether the item is checked or not when it is clicked.", Category = "Behavior", Default = false)]
    public bool CheckOnClick
    {
        get => __checkOnClick;
        set { __checkOnClick = value; }
    }

    public Key ShortcutKey => __key;
    public Modifiers ShortcutModifiers => __mods;

    public void SetShortcut(Key key, Modifiers modifiers)
    {
        __key = key;
        __mods = modifiers;
        Changed();
    }

    // The shortcut as a text ("Ctrl+Shift+S", "F5"): what a form file gives (`shortcut: "Ctrl+O"`); "" removes it.
    [Property("The keys that choose the item from the keyboard (Ctrl+S).", Category = "Behavior")]
    public string Shortcut
    {
        get => ShortcutText;
        set
        {
            Key key = Key.None;
            Modifiers mods = Modifiers.None;
            string[] parts = value == null ? new string[0] : value.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim().ToLower();
                if (p.Length == 0)
                    continue;

                if (p == "ctrl" || p == "control")
                    mods = mods | Modifiers.Control;
                else if (p == "alt")
                    mods = mods | Modifiers.Alt;
                else if (p == "shift")
                    mods = mods | Modifiers.Shift;
                else if (p == "meta")
                    mods = mods | Modifiers.Meta;
                else
                    for (int k = 8; k < 256; k++)
                        if (KeyName((Key)k).ToLower() == p)
                            key = (Key)k;
            }

            SetShortcut(key, key == Key.None ? Modifiers.None : mods);
        }
    }

    // "Ctrl+Shift+S"; empty if there is none.
    public string ShortcutText
    {
        get
        {
            if (__key == Key.None)
                return "";

            string s = "";
            if ((__mods & Modifiers.Control) != 0) s += "Ctrl+";
            if ((__mods & Modifiers.Alt) != 0) s += "Alt+";
            if ((__mods & Modifiers.Shift) != 0) s += "Shift+";
            if ((__mods & Modifiers.Meta) != 0) s += "Meta+";
            return s + KeyName(__key);
        }
    }

    public static string KeyName(Key key)
    {
        int k = (int)key;
        if ((k >= 48 && k <= 57) || (k >= 65 && k <= 90))
            return ((char)k).ToString();

        if (k >= 112 && k <= 135)
            return "F" + (k - 111);

        switch (key)
        {
            case Key.Back: return "Backspace";
            case Key.Tab: return "Tab";
            case Key.Enter: return "Enter";
            case Key.Escape: return "Esc";
            case Key.Space: return "Space";
            case Key.PageUp: return "PgUp";
            case Key.PageDown: return "PgDn";
            case Key.End: return "End";
            case Key.Home: return "Home";
            case Key.Left: return "Left";
            case Key.Up: return "Up";
            case Key.Right: return "Right";
            case Key.Down: return "Down";
            case Key.Insert: return "Ins";
            case Key.Delete: return "Del";
            case Key.Comma: return ",";
            case Key.Period: return ".";
            case Key.Minus: return "-";
            case Key.Equals: return "=";
            case Key.Slash: return "/";
            default: return "Key" + k;
        }
    }

    public MenuItem? Parent => __parent;
    public int Count => __items.Count;
    public MenuItem this[int index] => __items[index];

    public MenuItem Add(MenuItem item)
    {
        if (item.__parent != null)
            item.__parent.Remove(item);

        item.__parent = this;
        item.SetBar(__bar);
        __items.Add(item);
        Changed();
        return item;
    }

    public MenuItem Add(string text) => Add(new MenuItem(text));
    public MenuItem Add(string text, Action click) => Add(new MenuItem(text, click));
    public MenuItem AddSeparator() => Add(MenuItem.Separator());

    public void Remove(MenuItem item)
    {
        if (__items.Remove(item))
        {
            item.__parent = null;
            item.SetBar(null);
            Changed();
        }
    }

    public void Clear()
    {
        while (__items.Count > 0)
            Remove(__items[__items.Count - 1]);
    }

    internal void SetBar(MenuBar? bar)
    {
        __bar = bar;
        for (int i = 0; i < __items.Count; i++)
            __items[i].SetBar(bar);
    }

    private void Changed()
    {
        if (__bar != null)
            __bar.Changed();
    }

    // What a choice of the item does (the menu of the system, a shortcut, or the program).
    public void PerformClick()
    {
        if (!__enabled || __separator || __items.Count > 0)
            return;

        if (__checkOnClick)
            Checked = !__checked;

        if (Click != null)
            Click();
    }
}

public class MenuBar : Component
{
    public override IconKind DefaultIcon => IconKind.CmpMenu;

    private MenuItem __root = new MenuItem("");
    private Window? __window;
    private List<MenuItem> __ids = new List<MenuItem>();

    public MenuBar()
    {
        __root.SetBar(this);
    }

    // The items of the bar (the menus: File, Edit ...).
    public MenuItem Items => __root;

    public MenuItem Add(string text) => __root.Add(text);
    public MenuItem Add(MenuItem item) => __root.Add(item);

    internal void Attach(Window? window)
    {
        __window = window;
        Changed();
    }

    internal void Changed()
    {
        if (__window != null)
            __window.MenuChanged();
    }

    // The text for the system (forms_window_set_menu); the command ids of the items are made here (1, 2 ...).
    internal string Build()
    {
        __ids.Clear();
        StringBuilder sb = new StringBuilder();
        BuildItems(__root, 0, sb);
        return sb.ToString();
    }

    private void BuildItems(MenuItem parent, int depth, StringBuilder sb)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            MenuItem item = parent[i];
            __ids.Add(item);

            int flags = (item.Enabled ? 0 : 1) | (item.Checked ? 2 : 0) | (item.IsSeparator ? 4 : 0);
            string text = item.Text.Replace("\n", " ").Replace("\t", " ");
            if (item.ShortcutKey != Key.None && depth > 0)
                text += "\t" + item.ShortcutText;

            sb.Append(depth).Append('\t').Append(__ids.Count).Append('\t').Append(flags).Append('\t').Append(text).Append('\n');
            BuildItems(item, depth + 1, sb);
        }
    }

    // The items of the last Build that have a picture: the command id and the item.
    internal List<MenuItem> Ids => __ids;

    // The item of a command id of the last Build.
    internal MenuItem? Find(int id) => id >= 1 && id <= __ids.Count ? __ids[id - 1] : null;

    // The command of a key, if an item has it; true when it ran.
    internal bool TryShortcut(Key key, Modifiers modifiers)
    {
        return TryShortcut(__root, key, modifiers);
    }

    private static bool TryShortcut(MenuItem parent, Key key, Modifiers modifiers)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            MenuItem item = parent[i];
            if (item.ShortcutKey == key && item.ShortcutModifiers == modifiers && item.Enabled && item.Count == 0)
            {
                item.PerformClick();
                return true;
            }

            if (TryShortcut(item, key, modifiers))
                return true;
        }

        return false;
    }
}
