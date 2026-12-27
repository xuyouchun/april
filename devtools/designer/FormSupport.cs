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
        AddTypeNames("Window Panel Label Button PictureBox TextBox CheckBox ListBox ComboBox Grid StackPanel TabControl ToolBar MenuBar StatusBar RadioButton ProgressBar TrackBar NumericUpDown GroupBox LinkLabel ListView DateTimePicker MonthCalendar SplitContainer TreeView");
        LineComments = new string[] { "//" };
        BlockCommentOpen = "/*";
        BlockCommentClose = "*/";
        Strings.Add(new StringRule("\"", "\"", '\\', false));
        OperatorChars = ":|=@";
        PunctuationChars = "(){}[],;";
        BlockOpen = "{";
        BlockClose = "}";
    }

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
