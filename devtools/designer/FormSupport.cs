/*
 *  April.Ide.Designer.dll
 *
 *  FormSupport / ResSupport: what the IDE knows of the languages `form` (System.Forms) and `res` (System.Resources): their words, comments and strings, and the
 *  templates of "Add New Item" (a form is the files Form1.form and Form1.form.cs or Form1.form.vb that the solution view shows as one node). The IDE gets them
 *  from the languages (LanguageAttribute.Support, `info { support "..." }` in the dialect), so that the libraries do not know the IDE.
 */

using System;
using System.Collections;
using April.DevTools.Languages;

public class FormSupport : LanguageSupport
{
    public FormSupport() : base("form")
    {
        Extensions = new string[] { ".form" };
        AddKeywords("form namespace true false");
        AddTypeNames("Window Panel Label Button PictureBox TextBox MaskedTextBox RichTextBox DataGrid PropertyGrid PrintPreviewControl Chart ChartSeries DataGridColumn ListViewColumn TreeNode BindingSource CheckBox ListBox CheckedListBox ComboBox Grid StackPanel FlowPanel TabControl TabPage ToolStrip ToolStripContainer ToolItem ToolButton ToolSplitButton ToolDropDownButton ToolLabel ToolSeparator ToolComboBox ToolTextBox ToolProgressBar StatusSection MenuBar StatusBar RadioButton ProgressBar TrackBar NumericUpDown GroupBox LinkLabel ListView DateTimePicker MonthCalendar SplitContainer TreeView");
        LineComments = new string[] { "//" };
        BlockCommentOpen = "/*";
        BlockCommentClose = "*/";
        Strings.Add(new StringRule("\"", "\"", '\\', false));
        OperatorChars = ":|=@";
        PunctuationChars = "(){}[],;";
        BlockOpen = "{";
        BlockClose = "}";
    }

    // A line of a .form file: `Type [name] (properties) {`, `key: value`, `form Name : Base`. The words are told by their place: the type of a node, the name that it gets, and
    // (after the word form) the name of the class and its base type; the key of a property stays a plain word.
    public override void ClassifyLine(string line, List<Token> tokens, int first)
    {
        bool atStart = true;
        for (int i = first; i < tokens.Count; i++)
        {
            Token t = tokens[i];
            TokenKind kind = t.Kind;
            if (kind == TokenKind.Text || kind == TokenKind.Comment)
                continue;

            if (kind == TokenKind.Punctuation)
            {
                char c = line[t.Start];
                if (c == '{' || c == '}')
                    atStart = true;
                else if (c == '(' || c == ')')
                    atStart = false;

                continue;
            }

            if (kind == TokenKind.Keyword && line.Substring(t.Start, t.Length) == "form")
            {
                // form Name : Base
                int name = FollowingWord(tokens, i + 1);
                if (name >= 0)
                {
                    Retell(tokens, name, TokenKind.Name);
                    int colon = Following(tokens, name + 1);
                    if (colon >= 0 && IsSign(tokens[colon], line, ':'))
                    {
                        int baseWord = FollowingWord(tokens, colon + 1);
                        if (baseWord >= 0)
                            Retell(tokens, baseWord, TokenKind.TypeName);
                    }
                }

                return;
            }

            if (!atStart || (kind != TokenKind.Identifier && kind != TokenKind.TypeName))
            {
                atStart = false;
                continue;
            }

            atStart = false;
            int next = Following(tokens, i + 1);
            if (next >= 0 && IsSign(tokens[next], line, ':'))
            {
                Retell(tokens, i, TokenKind.Identifier);       // key: value
                continue;
            }

            Retell(tokens, i, TokenKind.TypeName);
            if (next >= 0 && (tokens[next].Kind == TokenKind.Identifier || tokens[next].Kind == TokenKind.TypeName))
                Retell(tokens, next, TokenKind.Name);
        }
    }

    private static void Retell(List<Token> tokens, int index, TokenKind kind)
    {
        tokens[index] = new Token(kind, tokens[index].Start, tokens[index].Length);
    }

    // The next token that is not a blank (-1 at the end).
    private static int Following(List<Token> tokens, int start)
    {
        for (int i = start; i < tokens.Count; i++)
            if (tokens[i].Kind != TokenKind.Text)
                return i;

        return -1;
    }

    private static int FollowingWord(List<Token> tokens, int start)
    {
        int i = Following(tokens, start);
        return i >= 0 && (tokens[i].Kind == TokenKind.Identifier || tokens[i].Kind == TokenKind.TypeName) ? i : -1;
    }

    private static bool IsSign(Token t, string line, char c) => t.Kind == TokenKind.Operator && line[t.Start] == c;

    public override bool TrustLexer => true;

    public override string ItemGroupTitle => "Forms";

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        list.Add(new ItemTemplate("form-cs", "Form (C#)", "A window: Form1.form for the layout and Form1.form.cs for the code.", "Forms", "Form1.form"));
        list.Add(new ItemTemplate("form-vb", "Form (Visual Basic)", "A window: Form1.form for the layout and Form1.form.vb for the code.", "Forms", "Form1.form"));
        list.Add(new ItemTemplate("form-file", "Form Layout File", "A layout file (.form) alone.", "Forms", "Layout1.form"));
        return list;
    }

    public override List<string> GetItemImports(string templateId)
    {
        List<string> imports = new List<string>();
        imports.Add("System.Forms");
        return imports;
    }

    public override List<ItemFile> CreateItem(ItemRequest request)
    {
        List<ItemFile> files = new List<ItemFile>();
        string name = ItemText.WithoutExtension(request.Name.Trim(), ".form");
        string id = ItemText.Identifier(name);
        string text = "form " + id + " : Window\n{\n    title: \"" + id + "\"\n    size: 640 x 480\n}\n";

        switch (request.TemplateId)
        {
            case "form-cs":
                files.Add(new ItemFile(name + ".form", text));
                files.Add(new ItemFile(name + ".form.cs", "using System;\nusing System.Forms;\n\npublic partial class " + id + "\n{\n}\n"));
                break;

            case "form-vb":
                files.Add(new ItemFile(name + ".form", text));
                files.Add(new ItemFile(name + ".form.vb", "Imports System\nImports System.Forms\n\nPartial Public Class " + id + "\nEnd Class\n"));
                break;

            case "form-file":
                files.Add(new ItemFile(name + ".form", text));
                break;
        }

        return files;
    }
}

public class ResSupport : LanguageSupport
{
    public ResSupport() : base("res")
    {
        Extensions = new string[] { ".res" };
        AddKeywords("resources namespace image bytes string base64 hex");
        LineComments = new string[] { "//" };
        BlockCommentOpen = "/*";
        BlockCommentClose = "*/";
        Strings.Add(new StringRule("\"", "\"", '\\', false));
        OperatorChars = "";
        PunctuationChars = "{};,";
        BlockOpen = "{";
        BlockClose = "}";
    }

    public override string ItemGroupTitle => "Forms";

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        list.Add(new ItemTemplate("res-file", "Resource File", "The images, bytes and texts of a class (Form1.form.res is the ones of Form1).", "Forms", "Form1.form.res"));
        return list;
    }

    public override List<string> GetItemImports(string templateId)
    {
        List<string> imports = new List<string>();
        imports.Add("System.Resources");
        return imports;
    }

    public override List<ItemFile> CreateItem(ItemRequest request)
    {
        List<ItemFile> files = new List<ItemFile>();
        if (request.TemplateId != "res-file")
            return files;

        string name = ItemText.WithoutExtension(request.Name.Trim(), ".res");
        // Form1.form.res is the resources of the class Form1.
        string cls = name.EndsWith(".form") ? name.Substring(0, name.Length - 5) : name;
        files.Add(new ItemFile(name + ".res", "resources " + ItemText.Identifier(cls) + "\n{\n}\n"));
        return files;
    }
}
