/*
 *  April.Ide.Designer.dll
 *
 *  FormRefs: the properties of a form that name another thing of the program: a component of the form (`contextMenu: ctx`, `imageList: icons`, `dataSource: items`) or a
 *  resource (`image: @logo`). When the thing goes (the node is deleted, the resource is removed) the property that named it goes too, so that no property names what is not
 *  there. The changes are given as text changes, to be made in one step of the undo.
 */

using System;
using System.Collections;

public static class FormRefs
{
    // The type of the component that a property names ("" for a property that does not name a component).
    public static string ComponentTypeOf(string key)
    {
        switch (key.ToLower())
        {
            case "contextmenu": return "ContextMenu";
            case "imagelist": return "ImageList";
            case "datasource": return "BindingSource";
        }

        return "";
    }

    // The text that the choice "no component" has in the list of a property.
    public const string None = "(none)";

    // The change that takes `key: value` out of the text, with the comma that separates it (or its line, when it has a line of its own).
    public static TextChange RemovalOf(string text, FormProperty p)
    {
        int start = p.Start, end = p.End;
        int back = start;
        while (back > 0 && (text[back - 1] == ' ' || text[back - 1] == '\t'))
            back--;

        if (back > 0 && text[back - 1] == ',')
            return new TextChange(back - 1, end - (back - 1), "");

        int ahead = end;
        while (ahead < text.Length && (text[ahead] == ' ' || text[ahead] == '\t'))
            ahead++;

        if (ahead < text.Length && text[ahead] == ',')
        {
            ahead++;
            while (ahead < text.Length && (text[ahead] == ' ' || text[ahead] == '\t'))
                ahead++;

            return new TextChange(start, ahead - start, "");
        }

        // alone in its line: the line goes
        if (back == 0 || text[back - 1] == '\n')
        {
            int lineEnd = ahead;
            if (lineEnd < text.Length && text[lineEnd] == '\r')
                lineEnd++;

            if (lineEnd < text.Length && text[lineEnd] == '\n')
                lineEnd++;

            return new TextChange(back, lineEnd - back, "");
        }

        return new TextChange(start, end - start, "");
    }

    // The names of the node and of all that it holds.
    public static void NamesOf(FormNode node, List<string> names)
    {
        if (node.Name.Length > 0)
            names.Add(node.Name);

        for (int i = 0; i < node.Children.Count; i++)
            NamesOf(node.Children[i], names);
    }

    private static bool Inside(FormNode node, List<FormNode> going)
    {
        FormNode? n = node;
        while (n != null)
        {
            if (going.IndexOf(n) >= 0)
                return true;

            n = n.Parent;
        }

        return false;
    }

    // The changes that take away the properties (contextMenu, imageList, dataSource) of the nodes that stay, which name one of the nodes that go.
    public static void ClearComponents(FormNode root, List<FormNode> going, string text, List<TextChange> changes)
    {
        List<string> names = new List<string>();
        for (int i = 0; i < going.Count; i++)
            NamesOf(going[i], names);

        if (names.Count > 0)
            Walk(root, going, names, text, changes);
    }

    private static void Walk(FormNode node, List<FormNode> going, List<string> names, string text, List<TextChange> changes)
    {
        if (going.IndexOf(node) >= 0)
            return;

        for (int i = 0; i < node.Properties.Count; i++)
        {
            FormProperty p = node.Properties[i];
            if (ComponentTypeOf(p.Key).Length > 0 && names.IndexOf(p.Value.Source.Trim()) >= 0)
                changes.Add(RemovalOf(text, p));
        }

        for (int i = 0; i < node.Children.Count; i++)
            Walk(node.Children[i], going, names, text, changes);
    }

    // The text of a form without the properties that name the resource (`@name`, or `@Class.name` of the class of the res file).
    public static string ClearResource(string text, string name, string className)
    {
        FormFile file = FormSyntax.Parse(text);
        List<TextChange> changes = new List<TextChange>();
        for (int i = 0; i < file.Forms.Count; i++)
            WalkResource(file.Forms[i], name, className, text, changes);

        if (changes.Count == 0)
            return text;

        changes.Sort((a, b) => b.Position - a.Position);
        string result = text;
        for (int i = 0; i < changes.Count; i++)
            result = result.Substring(0, changes[i].Position) + changes[i].Text + result.Substring(changes[i].Position + changes[i].Length);

        return result;
    }

    private static void WalkResource(FormNode node, string name, string className, string text, List<TextChange> changes)
    {
        for (int i = 0; i < node.Properties.Count; i++)
        {
            FormProperty p = node.Properties[i];
            string s = p.Value.Source.Trim();
            if (p.Value.Kind == FormValueKind.Resource && (s == "@" + name || (className.Length > 0 && s == "@" + className + "." + name)))
                changes.Add(RemovalOf(text, p));
        }

        for (int i = 0; i < node.Children.Count; i++)
            WalkResource(node.Children[i], name, className, text, changes);
    }
}
