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

    // Form1.form: the code beside it is a part of the class Form1.
    public override CompanionRequest? DescribeCompanion(string path)
    {
        List<CompanionType> types = new List<CompanionType>();
        types.Add(new CompanionType(CompanionNames.ClassOf(path), false));
        return new CompanionRequest(path, Name, types, "");
    }

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        // a form with its code: one template for each language that can write the code of a form (form-cs, form-vb)
        List<LanguageSupport> languages = Languages.CompanionLanguages("form");
        for (int i = 0; i < languages.Count; i++)
        {
            string ext = languages[i].CompanionExtension;
            string title = languages[i].ProjectTitle;
            list.Add(new ItemTemplate("form-" + ext.TrimStart('.'), "Form (" + title + ")", "A window: Form1.form for the layout and Form1.form" + ext + " for the code.", "Forms", "Form1.form"));
        }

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

        if (request.TemplateId == "form-file")
        {
            files.Add(new ItemFile(name + ".form", text));
            return files;
        }

        // form-<extension of a language>: the layout and the code that the language writes
        List<LanguageSupport> languages = Languages.CompanionLanguages("form");
        for (int i = 0; i < languages.Count; i++)
        {
            string ext = languages[i].CompanionExtension;
            if (request.TemplateId != "form-" + ext.TrimStart('.'))
                continue;

            CompanionCode? code = languages[i].CreateCompanion(new CompanionRequest(name + ".form", "form", id, ""));
            if (code != null)
            {
                files.Add(new ItemFile(name + ".form", text));
                files.Add(new ItemFile(name + ".form" + ext, code.Text));
            }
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

    // A name in a resource file is a new one: the words of the text are of no use there.
    public override bool OffersWords => false;

    // The words of the language are a few and fixed: the lexer says them, whatever the compiler answered (it says none when the file has a mistake it stops at).
    public override bool TrustLexer => true;

    public override string ItemGroupTitle => "Forms";

    // Form1.form.res: the code beside it is a part of the class Form1 and of its class Resources (the namespace is the one of the file).
    public override CompanionRequest? DescribeCompanion(string path)
    {
        List<CompanionType> types = new List<CompanionType>();
        types.Add(new CompanionType(CompanionNames.ClassOf(path), false));
        types.Add(new CompanionType("Resources", true));
        return new CompanionRequest(path, Name, types, CompanionNames.NamespaceOfRes(path));
    }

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

// The class of a file of the forms (`Form1.form.res` is of Form1) and the namespace that a resource file has.
public static class CompanionNames
{
    public static string ClassOf(string path)
    {
        string name = System.IO.Path.GetFileName(path);
        int dot = name.IndexOf('.');
        return ItemText.Identifier(dot > 0 ? name.Substring(0, dot) : name);
    }

    public static string NamespaceOfRes(string path)
    {
        try
        {
            string[] lines = System.IO.File.ReadAllText(path).Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("namespace ") && line.EndsWith(";"))
                    return line.Substring(10, line.Length - 11).Trim();
            }
        }
        catch (Exception)
        {
        }

        return "";
    }
}
