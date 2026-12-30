/*
 *  April.Ide.Designer.dll
 *
 *  FormKnown: the properties that the property editor lists for a control even when the form file does not tell them yet (with the value that the control has), and the colors of the file. What each property is (its text, its group) is told by its [Property] in System.Forms. A table, not the reflection of the control (see FormEvents): the controls that the table does not know
 *  show the properties that they have in the file.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.ToolItems;
using System.Reflection;

public class KnownProperty
{
    public string Key = "";
    public string Value = "";
    public List<string> Choices = new List<string>();      // when there are some, the value is one of them
    public bool IsColor;
    public bool IsImage;
    public Type? PropertyType;                             // tells the editor of the value (PropertyEditors)

    public KnownProperty(string key, string value)
    {
        Key = key;
        Value = value;
    }
}

public static class FormKnown
{
    private static List<string> Bools()
    {
        List<string> list = new List<string>();
        list.Add("true");
        list.Add("false");
        return list;
    }

    // The anchors as the file tells them: `Left | Top`.
    public static string AnchorText(Anchor anchor)
    {
        string text = "";
        if ((anchor & Anchor.Left) != Anchor.None) text += "Left";
        if ((anchor & Anchor.Top) != Anchor.None) text += (text.Length > 0 ? " | " : "") + "Top";
        if ((anchor & Anchor.Right) != Anchor.None) text += (text.Length > 0 ? " | " : "") + "Right";
        if ((anchor & Anchor.Bottom) != Anchor.None) text += (text.Length > 0 ? " | " : "") + "Bottom";
        return text.Length == 0 ? "None" : text;
    }

    private static string Flag(bool value) => value ? "true" : "false";

    // The text of a value that is a string of the form file (`"a \"b\""` is `a "b"`), and the string of a text.
    public static string Unquote(string source)
    {
        if (source.Length < 2 || source[0] != '"' || source[source.Length - 1] != '"')
            return source;

        string inside = source.Substring(1, source.Length - 2);
        string result = "";
        for (int i = 0; i < inside.Length; i++)
        {
            if (inside[i] == '\\' && i + 1 < inside.Length && (inside[i + 1] == '"' || inside[i + 1] == '\\'))
                i++;

            result += inside[i];
        }

        return result;
    }

    public static string QuoteText(string text) => Quote(text);

    // The nodes that are the items of a tool strip: the classes of System.Forms.ToolItems, and the old `ToolItem (kind: X)`.
    public static bool IsToolItem(string type)
    {
        switch (type)
        {
            case "ToolItem":
            case "ToolButton":
            case "ToolSplitButton":
            case "ToolDropDownButton":
            case "ToolLabel":
            case "ToolSeparator":
            case "ToolComboBox":
            case "ToolTextBox":
            case "ToolProgressBar":
                return true;
            default:
                return false;
        }
    }

    // The class of the item of a kind (Button, Label, SplitButton, DropDownButton, Separator, ComboBox, TextBox, ProgressBar).
    public static string ToolItemType(string kind) => "Tool" + kind;

    // Whether the node is an item that has a menu under it (a split button or a drop-down button).
    public static bool HasDropDown(FormNode node)
    {
        if (node.TypeName == "ToolSplitButton" || node.TypeName == "ToolDropDownButton")
            return true;

        if (node.TypeName != "ToolItem")
            return false;

        FormProperty? p = node.Property("kind");
        return p != null && (p.Value.Source.Trim() == "SplitButton" || p.Value.Source.Trim() == "DropDownButton");
    }

    public static bool IsQuoted(string source) => source.Length >= 2 && source[0] == '"' && source[source.Length - 1] == '"';

    private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static KnownProperty Bool(string key, bool value)
    {
        KnownProperty p = new KnownProperty(key, Flag(value));
        p.Choices = Bools();
        p.PropertyType = typeof(bool);
        return p;
    }

    private static string Two(int v)
    {
        string h = "0123456789abcdef";
        return h.Substring((v >> 4) & 15, 1) + h.Substring(v & 15, 1);
    }

    private static string Numbers(List<double> values)
    {
        string text = "";
        for (int i = 0; i < values.Count; i++)
            text += (i > 0 ? " " : "") + values[i];

        return text;
    }

    public static string Hex(Color c) => "#" + Two(c.R) + Two(c.G) + Two(c.B);

    private static int HexValue(string text)
    {
        int v = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = Char.ToLower(text[i]);
            int d = ch >= '0' && ch <= '9' ? ch - '0' : (ch >= 'a' && ch <= 'f' ? ch - 'a' + 10 : -1);
            if (d < 0)
                return -1;

            v = v * 16 + d;
        }

        return v;
    }

    // The color of `#rgb`, `#rrggbb` or `#aarrggbb`; false when the text is not one.
    public static bool TryColor(string source, out Color color)
    {
        color = Color.Black;
        if (source.Length < 4 || source[0] != '#')
            return false;

        string hex = source.Substring(1);
        if (hex.Length == 3)
            hex = hex.Substring(0, 1) + hex.Substring(0, 1) + hex.Substring(1, 1) + hex.Substring(1, 1) + hex.Substring(2, 1) + hex.Substring(2, 1);

        int a = 255, at = 0;
        if (hex.Length == 8)
        {
            a = HexValue(hex.Substring(0, 2));
            at = 2;
        }
        else if (hex.Length != 6)
            return false;

        int r = HexValue(hex.Substring(at, 2)), g = HexValue(hex.Substring(at + 2, 2)), b = HexValue(hex.Substring(at + 4, 2));
        if (a < 0 || r < 0 || g < 0 || b < 0)
            return false;

        color = Color.FromArgb(a, r, g, b);
        return true;
    }

    // The properties that a component (a dialog, a timer) has to show, with its values.
    public static List<KnownProperty> ForComponent(Component? component)
    {
        List<KnownProperty> list = new List<KnownProperty>();
        Timer? timer = component as Timer;
        if (timer != null)
        {
            list.Add(new KnownProperty("interval", "" + timer.Interval));
            list.Add(Bool("enabled", timer.Enabled));
        }

        MenuItem? menuItem = component as MenuItem;
        if (menuItem != null)
        {
            list.Add(new KnownProperty("text", Quote(menuItem.Text)));
            list.Add(new KnownProperty("shortcut", Quote(menuItem.Shortcut)));
            list.Add(Bool("checked", menuItem.Checked));
            list.Add(Bool("checkOnClick", menuItem.CheckOnClick));
            list.Add(Bool("enabled", menuItem.Enabled));
        }

        DataGridColumn? gridColumn = component as DataGridColumn;
        if (gridColumn != null)
        {
            list.Add(new KnownProperty("title", Quote(gridColumn.Title)));
            list.Add(new KnownProperty("width", "" + gridColumn.Width));
            list.Add(new KnownProperty("dataProperty", Quote(gridColumn.DataProperty)));
            KnownProperty kind = new KnownProperty("kind", gridColumn.Kind.ToString());
            kind.PropertyType = typeof(DataGridColumnKind);
            list.Add(kind);
            list.Add(Bool("readOnly", gridColumn.ReadOnly));
        }

        ChartSeries? chartSeries = component as ChartSeries;
        if (chartSeries != null)
        {
            list.Add(new KnownProperty("title", Quote(chartSeries.Title)));
            list.Add(new KnownProperty("values", "[" + Numbers(chartSeries.Values) + "]"));
            list.Add(new KnownProperty("xValues", "[" + Numbers(chartSeries.XValues) + "]"));
            list.Add(Bool("ownKind", chartSeries.OwnKind));
            KnownProperty kind = new KnownProperty("kind", chartSeries.Kind.ToString());
            kind.Choices.Add("Line");
            kind.Choices.Add("Bar");
            kind.Choices.Add("Area");
            kind.Choices.Add("Scatter");
            kind.PropertyType = typeof(ChartType);
            list.Add(kind);
            list.Add(Bool("markers", chartSeries.Markers));
        }

        TreeNode? treeNode = component as TreeNode;
        if (treeNode != null)
        {
            list.Add(new KnownProperty("text", Quote(treeNode.Text)));
            list.Add(Bool("expanded", treeNode.Expanded));
            list.Add(Bool("checked", treeNode.Checked));
            list.Add(Bool("bold", treeNode.Bold));
            list.Add(new KnownProperty("imageIndex", "" + treeNode.ImageIndex));
        }

        ListViewColumn? listColumn = component as ListViewColumn;
        if (listColumn != null)
        {
            list.Add(new KnownProperty("title", Quote(listColumn.Title)));
            list.Add(new KnownProperty("width", "" + listColumn.Width));
        }

        StatusSection? section = component as StatusSection;
        if (section != null)
        {
            list.Add(new KnownProperty("text", Quote(section.Text)));
            list.Add(new KnownProperty("width", "" + section.Width));
        }

        ToolItem? toolItem = component as ToolItem;
        if (toolItem != null)
        {
            list.Add(new KnownProperty("text", Quote(toolItem.Text)));
            list.Add(new KnownProperty("tip", Quote(toolItem.Tip)));
            KnownProperty icon = new KnownProperty("icon", toolItem.Icon.ToString());
            icon.PropertyType = typeof(IconKind);
            list.Add(icon);
            KnownProperty picture = new KnownProperty("image", "");
            picture.IsImage = true;
            list.Add(picture);
            ToolHostItem? hosted = toolItem as ToolHostItem;
            if (hosted != null)
                list.Add(new KnownProperty("width", "" + hosted.Width));

            ToolComboBox? toolCombo = toolItem as ToolComboBox;
            if (toolCombo != null)
            {
                List<string> texts = new List<string>();
                for (int i = 0; i < toolCombo.Count; i++)
                    texts.Add(toolCombo.TextAt(i));

                KnownProperty comboItems = new KnownProperty("items", StringLists.ToSource(texts));
                comboItems.PropertyType = typeof(StringListValue);
                list.Add(comboItems);
            }

            list.Add(Bool("showIcon", toolItem.ShowIcon));
            list.Add(Bool("showText", toolItem.ShowText));
            list.Add(Bool("checked", toolItem.Checked));
            list.Add(Bool("enabled", toolItem.Enabled));
        }

        ContextMenu? menu = component as ContextMenu;
        if (menu != null)
        {
            string items = "";
            for (int i = 0; i < menu.Items.Count; i++)
                items += (i > 0 ? " " : "") + (menu.Items[i].IsSeparator ? "\"-\"" : Quote(menu.Items[i].Text));

            list.Add(new KnownProperty("items", "[" + items + "]"));
        }

        ColorDialog? color = component as ColorDialog;
        if (color != null)
        {
            list.Add(new KnownProperty("title", Quote(color.Title)));
            KnownProperty c = new KnownProperty("color", Hex(color.Color));
            c.IsColor = true;
            c.PropertyType = typeof(Color);
            list.Add(c);
        }

        FontDialog? font = component as FontDialog;
        if (font != null)
        {
            list.Add(new KnownProperty("title", Quote(font.Title)));
            list.Add(new KnownProperty("family", Quote(font.Family)));
            list.Add(new KnownProperty("size", "" + font.Size));
            list.Add(Bool("bold", font.Bold));
            list.Add(Bool("italic", font.Italic));
        }

        PrintDocument? document = component as PrintDocument;
        if (document != null)
        {
            list.Add(new KnownProperty("documentName", Quote(document.DocumentName)));
            list.Add(new KnownProperty("resolution", "" + document.Resolution));
            list.Add(Bool("landscape", document.Landscape));
        }

        PrintDialog? printDialog = component as PrintDialog;
        if (printDialog != null)
            list.Add(new KnownProperty("title", Quote(printDialog.Title)));

        PageSetupDialog? setupDialog = component as PageSetupDialog;
        if (setupDialog != null)
            list.Add(new KnownProperty("title", Quote(setupDialog.Title)));

        PrintPreviewDialog? previewDialog = component as PrintPreviewDialog;
        if (previewDialog != null)
            list.Add(new KnownProperty("title", Quote(previewDialog.Title)));

        NotifyIcon? tray = component as NotifyIcon;
        if (tray != null)
        {
            list.Add(new KnownProperty("text", Quote(tray.Text)));
            list.Add(Bool("visible", tray.Visible));
        }

        BindingSource? source = component as BindingSource;
        if (source != null)
        {
            list.Add(new KnownProperty("sort", Quote(source.Sort)));
            list.Add(new KnownProperty("filterProperty", Quote(source.FilterProperty)));
            list.Add(new KnownProperty("filterText", Quote(source.FilterText)));
        }

        ImageList? images = component as ImageList;
        if (images != null)
        {
            list.Add(new KnownProperty("imageWidth", "" + images.ImageWidth));
            list.Add(new KnownProperty("imageHeight", "" + images.ImageHeight));
        }

        ToolTip? tip = component as ToolTip;
        if (tip != null)
            list.Add(new KnownProperty("delay", "" + tip.Delay));

        FileDialog? dialog = component as FileDialog;
        if (dialog != null)
        {
            list.Add(new KnownProperty("title", Quote(dialog.Title)));
            list.Add(new KnownProperty("filter", Quote(dialog.Filter)));
            list.Add(new KnownProperty("initialDirectory", Quote(dialog.InitialDirectory)));
            list.Add(new KnownProperty("fileName", Quote(dialog.FileName)));
        }

        return list;
    }

    // The properties that the node has to show, with the values that its control has.
    public static List<KnownProperty> For(FormNode node, Control? control)
    {
        List<KnownProperty> list = new List<KnownProperty>();
        if (node.IsForm)
        {
            if (control != null)
                list.Add(new KnownProperty("size", control.Width + " x " + control.Height));

            return list;
        }

        if (control == null)
            return list;

        list.Add(new KnownProperty("x", "" + control.X));
        list.Add(new KnownProperty("y", "" + control.Y));
        list.Add(new KnownProperty("width", "" + control.Width));
        list.Add(new KnownProperty("height", "" + control.Height));
        KnownProperty dock = new KnownProperty("dock", control.Dock.ToString());
        dock.Choices.Add("None");
        dock.Choices.Add("Top");
        dock.Choices.Add("Bottom");
        dock.Choices.Add("Left");
        dock.Choices.Add("Right");
        dock.Choices.Add("Fill");
        dock.PropertyType = typeof(Dock);
        list.Add(dock);
        KnownProperty anchor = new KnownProperty("anchor", AnchorText(control.Anchor));
        anchor.Choices.Add("Left");
        anchor.Choices.Add("Top");
        anchor.Choices.Add("Right");
        anchor.Choices.Add("Bottom");
        anchor.PropertyType = typeof(Anchor);
        list.Add(anchor);
        list.Add(Bool("enabled", control.Enabled));
        list.Add(Bool("visible", control.Visible));
        KnownProperty back = new KnownProperty("backColor", Hex(control.BackColor));
        back.IsColor = true;
        back.PropertyType = typeof(Color);
        list.Add(back);
        list.Add(new KnownProperty("contextMenu", ""));
        KnownProperty fore = new KnownProperty("foreColor", Hex(control.ForeColor));
        fore.IsColor = true;
        fore.PropertyType = typeof(Color);
        list.Add(fore);

        // the items of a list: a collection, edited in a window
        ListBox? listBox = control as ListBox;
        ComboBox? comboBox = control as ComboBox;
        if (listBox != null || comboBox != null)
        {
            List<string> texts = new List<string>();
            int n = listBox != null ? listBox.Count : comboBox!.Count;
            for (int i = 0; i < n; i++)
                texts.Add(listBox != null ? listBox[i] : comboBox!.TextAt(i));

            KnownProperty itemsProperty = new KnownProperty("items", StringLists.ToSource(texts));
            itemsProperty.PropertyType = typeof(StringListValue);
            list.Add(itemsProperty);

            // the item that is chosen at the start (-1: none)
            KnownProperty chosen = new KnownProperty("selectedIndex", "" + (listBox != null ? listBox.SelectedIndex : comboBox!.SelectedIndex));
            chosen.Choices.Add("-1");
            for (int i = 0; i < n; i++)
                chosen.Choices.Add("" + i);

            chosen.PropertyType = typeof(int);
            list.Add(chosen);
        }

        string type = node.TypeName;
        switch (type)
        {
            case "Label":
            case "Button":
            case "CheckBox":
            case "RadioButton":
            case "LinkLabel":
            case "GroupBox":
                list.Add(new KnownProperty("text", Quote(control.Text)));
                break;
        }

        CheckBox? check = control as CheckBox;
        if (check != null)
            list.Add(Bool("checked", check.Checked));

        TextBox? box = control as TextBox;
        if (box != null)
        {
            list.Add(new KnownProperty("text", Quote(box.Text)));
            list.Add(new KnownProperty("placeholder", Quote(box.Placeholder)));
            list.Add(Bool("readOnly", box.ReadOnly));
            list.Add(Bool("multiline", box.Multiline));
        }

        PictureBox? picture = control as PictureBox;
        if (picture != null)
        {
            KnownProperty image = new KnownProperty("image", "");
            image.IsImage = true;
            list.Add(image);
            KnownProperty mode = new KnownProperty("sizeMode", picture.SizeMode.ToString());
            mode.Choices.Add("Normal");
            mode.Choices.Add("Center");
            mode.Choices.Add("Stretch");
            mode.Choices.Add("Zoom");
            mode.PropertyType = typeof(ImageMode);
            list.Add(mode);
        }

        Chart? chart = control as Chart;
        if (chart != null)
        {
            KnownProperty type = new KnownProperty("chartType", chart.ChartType.ToString());
            type.Choices.Add("Line");
            type.Choices.Add("Bar");
            type.Choices.Add("Area");
            type.Choices.Add("Scatter");
            type.Choices.Add("Pie");
            type.PropertyType = typeof(ChartType);
            list.Add(type);
            list.Add(new KnownProperty("title", Quote(chart.Title)));
            list.Add(new KnownProperty("xTitle", Quote(chart.XTitle)));
            list.Add(new KnownProperty("yTitle", Quote(chart.YTitle)));
            list.Add(Bool("showLegend", chart.ShowLegend));
            list.Add(Bool("showGrid", chart.ShowGrid));
        }

        PropertyGrid? propertyGrid = control as PropertyGrid;
        if (propertyGrid != null)
        {
            list.Add(Bool("toolbarVisible", propertyGrid.ToolbarVisible));
            list.Add(Bool("helpVisible", propertyGrid.HelpVisible));
        }

        TreeView? treeView = control as TreeView;
        if (treeView != null)
        {
            list.Add(Bool("checkBoxes", treeView.CheckBoxes));
            list.Add(Bool("cascadeChecks", treeView.CascadeChecks));
            list.Add(Bool("labelEdit", treeView.LabelEdit));
            list.Add(Bool("allowDrag", treeView.AllowDrag));
        }

        ListView? listView = control as ListView;
        if (listView != null)
        {
            KnownProperty view = new KnownProperty("view", listView.View.ToString());
            view.Choices.Add("Details");
            view.Choices.Add("List");
            view.Choices.Add("SmallIcon");
            view.Choices.Add("LargeIcon");
            view.Choices.Add("Tile");
            view.PropertyType = typeof(ListViewMode);
            list.Add(view);
            list.Add(Bool("checkBoxes", listView.CheckBoxes));
            list.Add(Bool("showGroups", listView.ShowGroups));
        }

        ProgressBar? progress = control as ProgressBar;
        if (progress != null)
        {
            list.Add(new KnownProperty("minimum", "" + progress.Minimum));
            list.Add(new KnownProperty("maximum", "" + progress.Maximum));
            list.Add(new KnownProperty("value", "" + progress.Value));
        }

        TrackBar? track = control as TrackBar;
        if (track != null)
        {
            list.Add(new KnownProperty("minimum", "" + track.Minimum));
            list.Add(new KnownProperty("maximum", "" + track.Maximum));
            list.Add(new KnownProperty("value", "" + track.Value));
        }

        return list;
    }
}
