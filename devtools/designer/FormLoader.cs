/*
 *  April.Ide.Designer
 *
 *  FormLoader: makes the controls of a form of the text (FormSyntax) at run time, with reflection, with no compile: it is what the designer shows. A mistake of one
 *  property (a name that the control has not, a value that is not of its type) is told in `Problems` and the rest goes on. The events and the codes `{= =}` are not
 *  run (they are the code of the program).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.ToolItems;
using System.Reflection;
using April.DevTools.Processes;

public class LoadedForm
{
    public FormNode Source = new FormNode();
    public Control Root = new Panel();
    public string Title = "";
    public int Width = 640, Height = 480;
    public bool IsWindow;                                           // the root is a window (the designer draws its frame), not a control
    public Dictionary<string, Control> Named = new Dictionary<string, Control>();
    public List<Control> Controls = new List<Control>();            // all of them, the root first
    public List<FormNode> Nodes = new List<FormNode>();             // the node of each of Controls
    public List<string> Problems = new List<string>();
    public List<Component> Components = new List<Component>();     // the nodes that have no face (a dialog, a timer): they are not in Controls
    public List<FormNode> ComponentNodes = new List<FormNode>();   // the node of each of Components

    public Component? ComponentOf(FormNode node)
    {
        int i = ComponentNodes.IndexOf(node);
        return i < 0 ? null : Components[i];
    }

    public FormNode? NodeOf(Control control)
    {
        int i = Controls.IndexOf(control);
        return i < 0 ? null : Nodes[i];
    }

    public Control? ControlOf(FormNode node)
    {
        int i = Nodes.IndexOf(node);
        return i < 0 ? null : Controls[i];
    }
}

public class FormLoader
{
    // The assemblies where the types of the controls are looked for (System.Forms is always there).
    public List<Assembly> Assemblies = new List<Assembly>();

    // The resources of the res file of the form: the value of the name (a Bitmap, a String), null when there is none. Without it `@logo` is not read.
    public Func<Object?, string> Resources = (name) => null;
    public bool ResourcesKnown;

    private Dictionary<string, Type?> __types = new Dictionary<string, Type?>();

    public FormLoader()
    {
        Assembly? forms = typeof(Control).Assembly;
        if (forms != null)
            Assemblies.Add(forms);
    }

    public Type? FindType(string name)
    {
        Type? found;
        if (__types.TryGetValue(name, out found))
            return found;

        found = null;
        for (int i = 0; i < Assemblies.Count && found == null; i++)
        {
            found = Assemblies[i].GetType(name);

            // The types of the library have no namespace in their names: System.Forms.Panel is Panel.
            string prefix = Assemblies[i].Name + ".";
            if (found == null && name.StartsWith(prefix))
                found = Assemblies[i].GetType(name.Substring(prefix.Length));
        }

        __types[name] = found;
        return found;
    }

    private static bool Derives(Type? type, string name)
    {
        while (type != null)
        {
            if (type.NameInAssembly == name)
                return true;

            type = type.BaseType;
        }

        return false;
    }

    public LoadedForm Load(FormNode form)
    {
        LoadedForm result = new LoadedForm();
        result.Source = form;

        IdeLog.Write("loader: find the type " + form.TypeName);
        Type? baseType = FindType(form.TypeName);
        IdeLog.Write("loader: type " + (baseType == null ? "not found" : "found"));
        Control? kit = baseType == null ? KnownControl(form.TypeName) : null;
        IdeLog.Write("loader: kit " + (kit == null ? "none" : "made"));
        Control root;
        bool window = (baseType == null && kit == null) || Derives(baseType, "Window");
        if (baseType == null && kit == null && form.TypeName != "Window")
            result.Problems.Add("the class '" + form.TypeName + "' is not known");

        if (window)
        {
            root = new Panel();
        }
        else if (kit != null)
        {
            root = kit;
        }
        else
        {
            Control? made = Make(baseType!, result);
            root = made == null ? new Panel() : made;
        }

        IdeLog.Write("loader: root made, window " + window);
        root.DesignMode = true;
        result.IsWindow = window;
        result.Root = root;
        result.Controls.Add(root);
        result.Nodes.Add(form);
        if (form.Name.Length > 0)
            result.Named[form.Name] = root;

        // The properties of the form itself: the title and the size are the ones of the window.
        for (int i = 0; i < form.Properties.Count; i++)
        {
            FormProperty p = form.Properties[i];
            string key = p.Key.ToLower();
            if (window && key == "title")
                result.Title = Unquote(p.Value.Source);
            else if (key == "size" && p.Value.Kind == FormValueKind.Size)
            {
                int w, h;
                Dims(p.Value.Source, out w, out h);
                result.Width = w;
                result.Height = h;
            }
            else if (key != "constructor")
                Apply(root, p, result);
        }

        IdeLog.Write("loader: properties of the form done");
        if (window)
            root.SetBounds(0, 0, result.Width, result.Height);

        for (int i = 0; i < form.Children.Count; i++)
        {
            IdeLog.Write("loader: child " + form.Children[i].TypeName + " " + form.Children[i].Name);
            AddChild(root, form.Children[i], result);
        }

        IdeLog.Write("loader: done");
        return result;
    }

    // The controls of the library that are made by name when the assembly cannot tell its types (a program that has the library linked in it has no table of types for
    // Assembly.GetType, as the IDE has): the properties are still found by the type of the object.
    public static Control? KnownControl(string name)
    {
        switch (name)
        {
            case "Panel": return new Panel();
            case "Label": return new Label();
            case "Button": return new Button();
            case "RadioButton": return new RadioButton();
            case "ProgressBar": return new ProgressBar();
            case "TrackBar": return new TrackBar();
            case "NumericUpDown": return new NumericUpDown();
            case "GroupBox": return new GroupBox();
            case "LinkLabel": return new LinkLabel();
            case "ListView": return new ListView();
            case "DateTimePicker": return new DateTimePicker();
            case "MonthCalendar": return new MonthCalendar();
            case "ListBox": return new ListBox();
            case "CheckedListBox": return new CheckedListBox();
            case "PictureBox": return new PictureBox();
            case "TextBox": return new TextBox();
            case "MaskedTextBox": return new MaskedTextBox();
            case "RichTextBox": return new RichTextBox();
            case "DataGrid": return new DataGrid();
            case "PropertyGrid": return new PropertyGrid();
            case "Chart": return new Chart();
            case "PrintPreviewControl": return new PrintPreviewControl();
            case "CheckBox": return new CheckBox();
            case "ComboBox": return new ComboBox();
            case "Grid": return new Grid();
            case "StackPanel": return new StackPanel();
            case "FlowPanel": return new FlowPanel();
            case "SplitContainer": return new SplitContainer();
            case "TabControl": return new TabControl();
            case "TabPage": return new TabPage();
            case "TreeView": return new TreeView();
            case "ToolStrip": { ToolStrip strip = new ToolStrip(); strip.ShowTips = false; return strip; }
            case "ToolStripContainer": return new ToolStripContainer();
            case "StatusBar": return new StatusBar();
        }

        return null;
    }

    private Control? Make(Type type, LoadedForm result)
    {
        Method? ctor = type.GetDefaultConstructor();
        if (ctor == null || type.IsAbstract)
        {
            result.Problems.Add("'" + type.NameInAssembly + "' cannot be made without arguments");
            return null;
        }

        try
        {
            Control? control = Activator.NewInstance(ctor, new Object?[0]) as Control;
            if (control == null)
                result.Problems.Add("'" + type.NameInAssembly + "' is not a control");

            return control;
        }
        catch (Exception e)
        {
            result.Problems.Add("'" + type.NameInAssembly + "': " + e.Message);
            return null;
        }
    }

    // The components of the library that are made by name (see KnownControl).
    public static Component? KnownComponent(string name)
    {
        switch (name)
        {
            case "OpenFileDialog": return new OpenFileDialog();
            case "SaveFileDialog": return new SaveFileDialog();
            case "FolderBrowserDialog": return new FolderBrowserDialog();
            case "Timer": return new Timer();
            case "ColorDialog": return new ColorDialog();
            case "FontDialog": return new FontDialog();
            case "PrintDocument": return new PrintDocument();
            case "PrintDialog": return new PrintDialog();
            case "PageSetupDialog": return new PageSetupDialog();
            case "PrintPreviewDialog": return new PrintPreviewDialog();
            case "ContextMenu": return new ContextMenu();
            case "ToolTip": return new ToolTip();
            case "NotifyIcon": return new NotifyIcon();
            case "ImageList": return new ImageList();
            case "BindingSource": return new BindingSource();
            case "BackgroundWorker": return new BackgroundWorker();
            case "MenuBar": return new MenuBar();
            case "MenuItem": return new MenuItem();
            case "ToolButton": return new ToolButton();
            case "ToolSplitButton": return new ToolSplitButton();
            case "ToolDropDownButton": return new ToolDropDownButton();
            case "ToolLabel": return new ToolLabel();
            case "ToolSeparator": return new ToolSeparator();
            case "ToolComboBox": return new ToolComboBox();
            case "ToolTextBox": return new ToolTextBox();
            case "ToolProgressBar": return new ToolProgressBar();
            case "StatusSection": return new StatusSection();
            case "DataGridColumn": return new DataGridColumn();
            case "ListViewColumn": return new ListViewColumn();
            case "TreeNode": return new TreeNode();
            case "ChartSeries": return new ChartSeries();
        }

        return null;
    }

    // Whether the type is made of a node that has no face: a component that is not a control.
    private bool IsComponentType(string name, Type? type)
    {
        if (name == "ToolItem" || KnownComponent(name) != null)
            return true;

        return type != null && Derives(type, "Component") && !Derives(type, "Control");
    }

    // The old way of writing an item of a tool strip, `ToolItem x (kind: SplitButton)` (a text "-" is a line): the item of the class that it means.
    public static ToolItem LegacyToolItem(FormNode node)
    {
        FormProperty? kind = node.Property("kind");
        string name = kind == null ? "Button" : kind.Value.Source.Trim();
        FormProperty? text = node.Property("text");
        if (kind == null && text != null && Unquote(text.Value.Source) == "-")
            name = "Separator";

        return (ToolItem)KnownComponent("Tool" + name) ?? new ToolButton();
    }

    // A node that is a component: it is made, named and given its properties; it is not put in the parent (the form owns it).
    private Component? AddComponent(FormNode node, Type? type, LoadedForm result)
    {
        Component? component = node.TypeName == "ToolItem" ? LegacyToolItem(node) : KnownComponent(node.TypeName);
        if (component == null && type != null)
        {
            try
            {
                Method? ctor = type.GetDefaultConstructor();
                if (ctor != null && !type.IsAbstract)
                    component = Activator.NewInstance(ctor, new Object?[0]) as Component;
            }
            catch (Exception e)
            {
                result.Problems.Add("line " + node.Line + ": '" + node.TypeName + "': " + e.Message);
            }
        }

        if (component == null)
        {
            result.Problems.Add("line " + node.Line + ": the component '" + node.TypeName + "' cannot be made");
            return null;
        }

        component.Name = node.Name;
        result.Components.Add(component);
        result.ComponentNodes.Add(node);
        for (int i = 0; i < node.Properties.Count; i++)
        {
            ApplyToComponent(component, node.Properties[i], result);
        }

        // the items of a menu are the nodes in it
        for (int i = 0; i < node.Children.Count; i++)
        {
            FormNode child = node.Children[i];
            // the items of a menu are made by the loader itself, no type is looked for (the name may be the one of another type of the program)
            Component? made = AddComponent(child, child.TypeName == "MenuItem" ? null : FindType(child.TypeName), result);
            TreeNode? treeNode = made as TreeNode;
            TreeNode? treeAbove = component as TreeNode;
            if (treeNode != null && treeAbove != null)
                treeAbove.Add(treeNode);

            MenuItem? item = made as MenuItem;
            if (item != null)
            {
                MenuBar? bar = component as MenuBar;
                ContextMenu? menu = component as ContextMenu;
                MenuItem? above = component as MenuItem;
                ToolMenuButton? tool = component as ToolMenuButton;
                if (tool != null)
                    tool.Menu.Add(item);
                else if (bar != null)
                    bar.Add(item);
                else if (menu != null)
                    menu.Add(item);
                else if (above != null)
                    above.Add(item);
            }
        }

        return component;
    }

    // The numbers of a list value (`[4 7 5]`, which may come as one number that has the others in it).
    public static List<double> NumberList(FormValue v)
    {
        List<double> list = new List<double>();
        List<FormValue> leaves = new List<FormValue>();
        if (v.Items.Count == 0)
            leaves.Add(v);

        for (int i = 0; i < v.Items.Count; i++)
        {
            if (v.Items[i].Items.Count > 0)
                leaves.AddRange(v.Items[i].Items);
            else
                leaves.Add(v.Items[i]);
        }

        for (int i = 0; i < leaves.Count; i++)
        {
            double d;
            if (Double.TryParse(leaves[i].Source.Trim(), out d))
                list.Add(d);
        }

        return list;
    }

    // The properties of a component are written by their names (no control keys: the places and the sizes).
    private void ApplyToComponent(Component target, FormProperty p, LoadedForm result)
    {
        string key = p.Key.ToLower();
        string where = "line " + p.Line + ": " + p.Key;
        if (p.Value.Kind == FormValueKind.Resource)
        {
            // a picture of a component (the image of a tool item)
            ApplyResource(target, p, result);
            return;
        }

        if ((key.Length > 2 && key.StartsWith("on") && p.Key[2] >= 'A' && p.Key[2] <= 'Z') || p.Value.Kind == FormValueKind.Code)
            return;

        // The pictures of an ImageList are resources of the res file; the menu of a tray icon is given by its name in the code
        if (key == "images" || key == "contextmenu")
            return;

        // the kind of an item of a tool strip is its class now (the old `kind:` is read when the item is made)
        if (key == "kind" && target is ToolItem)
            return;

        // The numbers of a series
        ChartSeries? series = target as ChartSeries;
        if (series != null && (key == "values" || key == "xvalues"))
        {
            List<double> numbers = NumberList(p.Value);
            if (key == "values")
                series.SetValues(numbers.ToArray());
            else
                series.SetXValues(numbers.ToArray());

            return;
        }

        // The items of a menu are texts ("-" is a line between groups).
        ContextMenu? menu = target as ContextMenu;
        if (menu != null && key == "items" && p.Value.Kind == FormValueKind.List)
        {
            for (int i = 0; i < p.Value.Items.Count; i++)
                menu.Add(Unquote(p.Value.Items[i].Source));

            return;
        }

        // The items of the list of a tool strip are texts
        ToolComboBox? toolCombo = target as ToolComboBox;
        if (toolCombo != null && key == "items" && p.Value.Kind == FormValueKind.List)
        {
            for (int i = 0; i < p.Value.Items.Count; i++)
                toolCombo.Add(Unquote(p.Value.Items[i].Source));

            return;
        }

        try
        {
            Property? property = FindProperty(Type.GetType(target), Pascal(p.Key));
            if (property == null || !property.CanWrite)
            {
                result.Problems.Add(where + ": the component has no property '" + Pascal(p.Key) + "' to write");
                return;
            }

            Object? value;
            if (!Convert(property.PropertyType!, p.Value, out value))
            {
                result.Problems.Add(where + ": the value " + p.Value.Source + " is not a " + property.PropertyType!.NameInAssembly);
                return;
            }

            property.SetValue(target, value);
        }
        catch (Exception e)
        {
            result.Problems.Add(where + ": " + e.Message);
        }
    }

    private void AddChild(Control parent, FormNode node, LoadedForm result)
    {
        Type? type = FindType(node.TypeName);
        if (IsComponentType(node.TypeName, type))
        {
            // the items of a tool strip are the nodes in it
            Component? made = AddComponent(node, type, result);
            ToolItem? tool = made as ToolItem;
            ToolStrip? strip = parent as ToolStrip;
            if (tool != null && strip != null)
                strip.Add(tool);

            // the parts of a status bar: the first one that is listed takes the place of the one that the bar has
            DataGridColumn? gridColumn = made as DataGridColumn;
            DataGrid? grid = parent as DataGrid;
            if (gridColumn != null && grid != null)
                grid.AddColumn(gridColumn);

            ChartSeries? chartSeries = made as ChartSeries;
            Chart? chart = parent as Chart;
            if (chartSeries != null && chart != null)
                chart.AddSeries(chartSeries);

            TreeNode? rootNode = made as TreeNode;
            TreeView? tree = parent as TreeView;
            if (rootNode != null && tree != null)
                tree.Nodes.Add(rootNode);

            ListViewColumn? listColumn = made as ListViewColumn;
            ListView? list = parent as ListView;
            if (listColumn != null && list != null)
                list.AddColumn(listColumn);

            StatusSection? section = made as StatusSection;
            StatusBar? bar = parent as StatusBar;
            if (section != null && bar != null)
            {
                if (node.Parent != null && node.Parent.Children.IndexOf(node) == 0)
                    bar.ClearSections();

                bar.AddSection(section.Text, section.Width);
            }

            return;
        }

        Control? control = null;
        if (type == null)
            control = KnownControl(node.TypeName);

        if (type == null && control == null)
            result.Problems.Add("line " + node.Line + ": the type '" + node.TypeName + "' is not known");
        else if (control == null)
            control = Make(type!, result);

        // A control that cannot be made is a place holder, so the tree of the nodes is the tree of the controls.
        if (control == null)
        {
            Panel holder = new Panel();
            holder.Border = true;
            holder.SetBounds(0, 0, 60, 24);
            control = holder;
        }

        result.Controls.Add(control);
        result.Nodes.Add(node);
        if (node.Name.Length > 0)
            result.Named[node.Name] = control;

        control.Name = node.Name;
        for (int i = 0; i < node.Properties.Count; i++)
            if (node.Properties[i].Key.ToLower() != "selectedindex")
                Apply(control, node.Properties[i], result);

        // the chosen item of a list is told after the items (whatever the order of the file is)
        for (int i = 0; i < node.Properties.Count; i++)
            if (node.Properties[i].Key.ToLower() == "selectedindex")
                Apply(control, node.Properties[i], result);

        for (int i = 0; i < node.Children.Count; i++)
            AddChild(control, node.Children[i], result);

        parent.Controls.Add(control);
    }

    ////////// ////////// ////////// ////////// //////////
    // The properties

    private static string Pascal(string key)
    {
        string[] parts = key.Split('.');
        string name = "";
        for (int i = 0; i < parts.Length; i++)
            name += parts[i].Length == 0 ? "" : parts[i].Substring(0, 1).ToUpper() + parts[i].Substring(1);

        return name;
    }

    private static Property? FindProperty(Type? type, string name)
    {
        while (type != null)
        {
            Property? p = type.GetProperty(name);
            if (p != null)
                return p;

            type = type.BaseType;
        }

        return null;
    }

    private static Method? FindMethod(Type? type, string name, int count)
    {
        while (type != null)
        {
            Array<Method> list = type.GetMethods(name);
            for (int i = 0; i < list.Length; i++)
                if (list[i].GetParameters().Length == count)
                    return list[i];

            type = type.BaseType;
        }

        return null;
    }

    private static void Dims(string text, out int width, out int height)
    {
        int x = text.IndexOf('x');
        int.TryParse(text.Substring(0, x).Trim(), out width);
        int.TryParse(text.Substring(x + 1).Trim(), out height);
    }

    // The text of a string of the file, with its escapes.
    public static string Unquote(string text)
    {
        if (text.Length < 2 || text[0] != '"')
            return text;

        string body = text.Substring(1, text.Length - 2);
        string result = "";
        for (int i = 0; i < body.Length; i++)
        {
            char c = body[i];
            if (c != '\\' || i + 1 >= body.Length)
            {
                result += c;
                continue;
            }

            i++;
            switch (body[i])
            {
                case 'n': result += '\n'; break;
                case 't': result += '\t'; break;
                case 'r': result += '\r'; break;
                case '0': result += '\0'; break;
                case 'u':
                {
                    if (i + 4 < body.Length)
                    {
                        result += (char)Hex(body.Substring(i + 1, 4));
                        i += 4;
                    }

                    break;
                }
                default: result += body[i]; break;
            }
        }

        return result;
    }

    private static int Hex(string text)
    {
        int n = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            int d = c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : 0;
            n = n * 16 + d;
        }

        return n;
    }

    private static int[] Numbers(FormValue value)
    {
        int[] n = new int[value.Items.Count];
        for (int i = 0; i < n.Length; i++)
            int.TryParse(value.Items[i].Source, out n[i]);

        return n;
    }

    // Gives a property to a control; a mistake is a problem of the result.
    private void Apply(Control control, FormProperty p, LoadedForm result)
    {
        string key = p.Key.ToLower();
        FormValue v = p.Value;
        string where = "line " + p.Line + ": " + p.Key;
        IdeLog.Write("loader: property " + p.Key + " = " + v.Source);

        try
        {
            // The events and the codes are the program's.
            if (key.Length > 2 && key.StartsWith("on") && p.Key[2] >= 'A' && p.Key[2] <= 'Z')
                return;

            if (v.Kind == FormValueKind.Resource)
            {
                ApplyResource(control, p, result);
                return;
            }

            // The code is the program's.
            if (v.Kind == FormValueKind.Code)
                return;

            // The menu of a control is a component of the form that the code gives it by its name (`contextMenu: ctx`).
            if (key == "contextmenu" || key == "imagelist" || key == "datasource")
                return;

            // A control that is not visible is still seen (and can be selected) while the form is designed.
            if (key == "visible")
                return;

            switch (key)
            {
                case "width":
                case "height":
                case "x":
                case "y":
                {
                    int[] n = Numbers(v);
                    if (v.Kind != FormValueKind.Number || n.Length != 1)
                    {
                        result.Problems.Add(where + ": a number is expected");
                        return;
                    }

                    if (key == "width") control.SetSize(n[0], control.Height);
                    else if (key == "height") control.SetSize(control.Width, n[0]);
                    else if (key == "x") control.SetLocation(n[0], control.Y);
                    else control.SetLocation(control.X, n[0]);
                    return;
                }
                case "size":
                    if (v.Kind == FormValueKind.Size)
                    {
                        int w, h;
                        Dims(v.Source, out w, out h);
                        control.SetSize(w, h);
                        return;
                    }

                    break;
                case "bounds":
                {
                    int[] n = Numbers(v);
                    if (v.Kind != FormValueKind.Number || n.Length != 4)
                    {
                        result.Problems.Add(where + ": four numbers are expected");
                        return;
                    }

                    control.SetBounds(n[0], n[1], n[2], n[3]);
                    return;
                }
                case "categories":
                {
                    Chart? chart = control as Chart;
                    if (chart == null || v.Kind != FormValueKind.List)
                    {
                        result.Problems.Add(where + ": the control has no categories");
                        return;
                    }

                    string[] names = new string[v.Items.Count];
                    for (int i = 0; i < names.Length; i++)
                        names[i] = Unquote(v.Items[i].Source);

                    chart.SetCategories(names);
                    return;
                }
                case "items":
                {
                    Method? add = FindMethod(Type.GetType(control), "Add", 1);
                    if (add == null || v.Kind != FormValueKind.List)
                    {
                        result.Problems.Add(where + ": the control has no Add(item)");
                        return;
                    }

                    for (int i = 0; i < v.Items.Count; i++)
                        add.Invoke(control, new Object?[] { Unquote(v.Items[i].Source) });

                    return;
                }
                case "checked":
                {
                    // the rows of a CheckedListBox that are checked at the start (the items come before, in the file)
                    CheckedListBox? list = control as CheckedListBox;
                    if (list != null && (v.Kind == FormValueKind.List || v.Kind == FormValueKind.Number))
                    {
                        // a list of numbers is one value that has the numbers in it
                        List<FormValue> numbers = new List<FormValue>();
                        for (int i = 0; i < v.Items.Count; i++)
                        {
                            if (v.Items[i].Items.Count > 0)
                                numbers.AddRange(v.Items[i].Items);
                            else
                                numbers.Add(v.Items[i]);
                        }

                        if (v.Kind == FormValueKind.Number && v.Items.Count == 0)
                            numbers.Add(v);

                        for (int i = 0; i < numbers.Count; i++)
                        {
                            int row;
                            if (int.TryParse(numbers[i].Source, out row))
                                list.SetItemChecked(row, true);
                        }

                        return;
                    }

                    break;
                }
                case "selected":
                    key = "selectedindex";
                    break;
                case "splitterdistance":
                {
                    SplitContainer? split = control as SplitContainer;
                    int[] n = Numbers(v);
                    if (split != null && n.Length == 1)
                    {
                        split.SplitterDistance = n[0];
                        return;
                    }

                    break;
                }
            }

            // The text needs no reflection.
            if (key == "text" && v.Kind == FormValueKind.Text)
            {
                control.Text = Unquote(v.Source);
                return;
            }

            // So does the dock.
            if (key == "dock" && v.Kind == FormValueKind.Names && v.Items.Count == 1)
            {
                string side = v.Items[0].Source;
                int dot = side.LastIndexOf('.');
                switch ((dot >= 0 ? side.Substring(dot + 1) : side).ToLower())
                {
                    case "none": control.Dock = System.Forms.Dock.None; return;
                    case "top": control.Dock = System.Forms.Dock.Top; return;
                    case "bottom": control.Dock = System.Forms.Dock.Bottom; return;
                    case "left": control.Dock = System.Forms.Dock.Left; return;
                    case "right": control.Dock = System.Forms.Dock.Right; return;
                    case "fill": control.Dock = System.Forms.Dock.Fill; return;
                }
            }

            string name = key == "selectedindex" ? "SelectedIndex" : Pascal(p.Key);
            IdeLog.Write("loader: reflect " + name);
            Type? ctype = Type.GetType(control);
            IdeLog.Write("loader: type of the control " + (ctype == null ? "none" : ctype.NameInAssembly));
            Property? property = FindProperty(ctype, name);
            IdeLog.Write("loader: property " + (property == null ? "not found" : "found"));
            if (property == null || !property.CanWrite)
            {
                result.Problems.Add(where + ": the control has no property '" + name + "' to write");
                return;
            }

            Object? value;
            if (!Convert(property.PropertyType!, v, out value))
            {
                result.Problems.Add(where + ": the value " + v.Source + " is not a " + property.PropertyType!.NameInAssembly);
                return;
            }

            IdeLog.Write("loader: set " + name);
            property.SetValue(control, value);
            IdeLog.Write("loader: set done");
        }
        catch (Exception e)
        {
            result.Problems.Add(where + ": " + e.Message);
        }
    }

    // `image: @logo`: the resource of the res file (if the designer has it) is the value of the property.
    private void ApplyResource(Object control, FormProperty p, LoadedForm result)
    {
        if (!ResourcesKnown)
            return;

        string name = p.Value.Source.StartsWith("@") ? p.Value.Source.Substring(1) : p.Value.Source;
        string where = "line " + p.Line + ": " + p.Key;
        Object? value = Resources(name);
        if (value == null)
        {
            result.Problems.Add(where + ": the resource '" + name + "' is not in the res file");
            return;
        }

        Property? property = FindProperty(Type.GetType(control), Pascal(p.Key));
        if (property == null || !property.CanWrite)
        {
            result.Problems.Add(where + ": the control has no property '" + Pascal(p.Key) + "' to write");
            return;
        }

        string type = property.PropertyType!.NameInAssembly;
        if ((type == "Bitmap" && value is Bitmap) || (type == "String" && value is String))
            property.SetValue(control, value);
        else
            result.Problems.Add(where + ": the resource '" + name + "' is not a " + type);
    }

    // The value of the file as a value of the type (what the compiler of C# does with the text that the language gives).
    private static bool Convert(Type type, FormValue v, out Object? value)
    {
        value = null;
        string name = type.NameInAssembly;

        if (type.IsEnum)
        {
            if (v.Kind != FormValueKind.Names)
                return false;

            string text = "";
            for (int i = 0; i < v.Items.Count; i++)
            {
                string item = v.Items[i].Source;
                int dot = item.LastIndexOf('.');
                text += (i > 0 ? ", " : "") + (dot >= 0 ? item.Substring(dot + 1) : item);
            }

            return Enum.TryParse(type, text, true, out value);
        }

        switch (name)
        {
            case "String":
                if (v.Kind != FormValueKind.Text)
                    return false;

                value = Unquote(v.Source);
                return true;
            case "Boolean":
                if (v.Kind != FormValueKind.Names || v.Items.Count != 1 || (v.Source != "true" && v.Source != "false"))
                    return false;

                Boolean flag = v.Source == "true";
                value = flag;
                return true;
            case "Int32":
            {
                int[] n = Numbers(v);
                if (v.Kind != FormValueKind.Number || n.Length != 1)
                    return false;

                value = n[0];
                return true;
            }
            case "Single":
            case "Double":
            {
                double d;
                if (v.Kind != FormValueKind.Number || v.Items.Count != 1 || !double.TryParse(v.Items[0].Source, out d))
                    return false;

                if (name == "Single")
                    value = (float)d;
                else
                    value = d;

                return true;
            }
            case "Thickness":
            {
                int[] n = Numbers(v);
                if (v.Kind != FormValueKind.Number)
                    return false;

                if (n.Length == 1) value = new Thickness(n[0]);
                else if (n.Length == 2) value = new Thickness(n[0], n[1]);
                else if (n.Length == 4) value = new Thickness(n[0], n[1], n[2], n[3]);
                else return false;

                return true;
            }
            case "Size":
            {
                if (v.Kind != FormValueKind.Size)
                    return false;

                int w, h;
                Dims(v.Source, out w, out h);
                value = new Size(w, h);
                return true;
            }
            case "Color":
            {
                if (v.Kind != FormValueKind.Color)
                    return false;

                string hex = v.Source.Substring(1);
                if (hex.Length == 3)
                    hex = hex.Substring(0, 1) + hex.Substring(0, 1) + hex.Substring(1, 1) + hex.Substring(1, 1) + hex.Substring(2, 1) + hex.Substring(2, 1);

                int r, g, b, a = 255;
                if (hex.Length != 6 && hex.Length != 8)
                    return false;

                int at = 0;
                if (hex.Length == 8)
                {
                    a = Hex(hex.Substring(0, 2));
                    at = 2;
                }

                r = Hex(hex.Substring(at, 2));
                g = Hex(hex.Substring(at + 2, 2));
                b = Hex(hex.Substring(at + 4, 2));
                value = Color.FromArgb(a, r, g, b);
                return true;
            }
        }

        return false;
    }
}
