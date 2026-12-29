/*
 *  April.Ide.Designer
 *
 *  FormSyntax: reads the text of a `.form` file (the language `form` of System.Forms, core_lib/System.Forms/Language/Form.dialect) as a tree that keeps the
 *  places of everything in the text, so the designer can change the text where it has to be changed (and leave the comments and the layout of the rest alone).
 *  It is the same grammar as the dialect (the compiler reads the file for the build; this one reads it for the design), see the tests.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;

public enum FormValueKind : int
{
    Text = 0,       // "text"
    Number,         // 8  or  8 4  or  1 2 3 4
    Size,           // 480 x 320
    Color,          // #336699
    List,           // [a b c]
    Names,          // top  or  left | right  or  Dock.Top
    Code,           // {= code =}
    Resource,       // @logo: a resource of the res file of the form
}

public class FormDiagnostic
{
    public string Message = "";
    public int Offset;
    public int Line;        // from 1
    public int Column;      // from 1
}

public class FormValue
{
    public FormValueKind Kind;
    public string Source = "";              // the text of the value as it is written
    public int Start, End;                  // [Start, End) in the text
    public List<FormValue> Items = new List<FormValue>();       // a List: its items; Number: one for each number; Names: one for each name
}

public class FormProperty
{
    public string Key = "";
    public FormValue Value = new FormValue();
    public int Start, End;                  // the whole `key: value`
    public int KeyStart;
    public int Line;
}

// A control of the tree, or a form (the class that is made, and the class that it derives from).
public class FormNode
{
    public bool IsForm;
    public string TypeName = "";            // the type of the control; for a form: the base class
    public string Name = "";                // the name of the control (it is a field); for a form: the name of the class
    public List<FormProperty> Properties = new List<FormProperty>();     // those of ( ) first, then those of { }
    public List<FormNode> Children = new List<FormNode>();
    public FormNode? Parent;
    public int Start, End;                  // the node, from the type to the closing bracket
    public int NameStart = -1;
    public int AttrsStart = -1, AttrsEnd = -1;          // ( ... ), -1 when there is none
    public int BodyStart = -1, BodyEnd = -1;            // { ... }
    public int Line;

    public FormProperty? Property(string key)
    {
        for (int i = 0; i < Properties.Count; i++)
            if (string.Equals(Properties[i].Key, key, StringComparison.OrdinalIgnoreCase))
                return Properties[i];

        return null;
    }
}

public class FormFile
{
    public string Text = "";
    public string Namespace = "";
    public List<FormNode> Forms = new List<FormNode>();
    public List<FormDiagnostic> Errors = new List<FormDiagnostic>();

    public bool IsValid => Errors.Count == 0;

    // The line (from 1) and the column (from 1) of an offset of the text.
    public void Where(int offset, out int line, out int column)
    {
        FormSyntax.Where(Text, offset, out line, out column);
    }
}

public enum FormTokenKind : int
{
    End = 0,
    Name,
    Number,
    Dims,
    String,
    Color,
    Resource,
    Embed,
    Colon,
    Open,       // (
    Close,      // )
    Begin,      // {
    Finish,     // }
    ListOpen,   // [
    ListClose,  // ]
    Bar,        // |
    Bad,
}

public class FormToken
{
    public FormTokenKind Kind;
    public int Start, End;
    public string Text = "";
}

public class FormSyntax
{
    private string __text;
    private List<FormToken> __tokens = new List<FormToken>();
    private int __at;
    private FormFile __file = new FormFile();

    private FormSyntax(string text)
    {
        __text = text;
        __file.Text = text;
    }

    public static void Where(string text, int offset, out int line, out int column)
    {
        line = 1;
        column = 1;
        int end = Math.Min(offset, text.Length);
        for (int i = 0; i < end; i++)
        {
            if (text[i] == '\n')
            {
                line++;
                column = 1;
            }
            else
                column++;
        }
    }

    // Reads a text. The result has the errors (the first one stops the reading of the form that it is in); what was read before it is there.
    public static FormFile Parse(string text)
    {
        FormSyntax s = new FormSyntax(text);
        s.Lex();
        s.ReadFile();
        return s.__file;
    }

    ////////// ////////// ////////// ////////// //////////
    // The tokens

    private static bool IsNameStart(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '_';
    private static bool IsNameChar(char c) => IsNameStart(c) || (c >= '0' && c <= '9');
    private static bool IsDigit(char c) => c >= '0' && c <= '9';

    private void Add(FormTokenKind kind, int start, int end)
    {
        FormToken t = new FormToken();
        t.Kind = kind;
        t.Start = start;
        t.End = end;
        t.Text = __text.Substring(start, end - start);
        __tokens.Add(t);
    }

    private void Lex()
    {
        string s = __text;
        int n = s.Length, i = 0;

        while (i < n)
        {
            char c = s[i];

            // blanks: the commas and the semicolons are blanks too
            if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == ',' || c == ';')
            {
                i++;
                continue;
            }

            if (c == '/' && i + 1 < n && s[i + 1] == '/')
            {
                while (i < n && s[i] != '\n')
                    i++;

                continue;
            }

            if (c == '/' && i + 1 < n && s[i + 1] == '*')
            {
                int depth = 1;
                i += 2;
                while (i < n && depth > 0)
                {
                    if (i + 1 < n && s[i] == '/' && s[i + 1] == '*') { depth++; i += 2; }
                    else if (i + 1 < n && s[i] == '*' && s[i + 1] == '/') { depth--; i += 2; }
                    else i++;
                }

                continue;
            }

            int start = i;

            if (c == '{' && i + 1 < n && s[i + 1] == '=')
            {
                int close = s.IndexOf("=}", i + 2);
                if (close < 0)
                {
                    Add(FormTokenKind.Bad, i, n);
                    i = n;
                }
                else
                {
                    i = close + 2;
                    Add(FormTokenKind.Embed, start, i);
                }

                continue;
            }

            if (c == '"')
            {
                i++;
                while (i < n && s[i] != '"' && s[i] != '\n')
                {
                    if (s[i] == '\\' && i + 1 < n)
                        i++;

                    i++;
                }

                if (i < n && s[i] == '"')
                {
                    i++;
                    Add(FormTokenKind.String, start, i);
                }
                else
                    Add(FormTokenKind.Bad, start, i);

                continue;
            }

            if (c == '@' && i + 1 < n && IsNameStart(s[i + 1]))
            {
                i++;
                while (i < n && IsNameChar(s[i]))
                    i++;

                // @Class.name: a resource of the res file of the project
                if (i + 1 < n && s[i] == '.' && IsNameStart(s[i + 1]))
                {
                    i++;
                    while (i < n && IsNameChar(s[i]))
                        i++;
                }

                Add(FormTokenKind.Resource, start, i);
                continue;
            }

            if (c == '#')
            {
                i++;
                while (i < n && ((s[i] >= '0' && s[i] <= '9') || (s[i] >= 'a' && s[i] <= 'f') || (s[i] >= 'A' && s[i] <= 'F')))
                    i++;

                Add(FormTokenKind.Color, start, i);
                continue;
            }

            if (IsDigit(c) || (c == '-' && i + 1 < n && IsDigit(s[i + 1])))
            {
                if (c == '-')
                    i++;

                while (i < n && IsDigit(s[i]))
                    i++;

                // 480 x 320 (digits, blanks, x, blanks, digits)
                int j = i;
                while (j < n && (s[j] == ' ' || s[j] == '\t'))
                    j++;

                if (c != '-' && j < n && s[j] == 'x')
                {
                    int k = j + 1;
                    while (k < n && (s[k] == ' ' || s[k] == '\t'))
                        k++;

                    if (k < n && IsDigit(s[k]))
                    {
                        while (k < n && IsDigit(s[k]))
                            k++;

                        Add(FormTokenKind.Dims, start, k);
                        i = k;
                        continue;
                    }
                }

                if (i < n && s[i] == '.' && i + 1 < n && IsDigit(s[i + 1]))
                {
                    i++;
                    while (i < n && IsDigit(s[i]))
                        i++;
                }

                Add(FormTokenKind.Number, start, i);
                continue;
            }

            if (IsNameStart(c))
            {
                while (i < n && IsNameChar(s[i]))
                    i++;

                while (i + 1 < n && s[i] == '.' && IsNameStart(s[i + 1]))
                {
                    i++;
                    while (i < n && IsNameChar(s[i]))
                        i++;
                }

                Add(FormTokenKind.Name, start, i);
                continue;
            }

            i++;
            switch (c)
            {
                case ':': Add(FormTokenKind.Colon, start, i); break;
                case '(': Add(FormTokenKind.Open, start, i); break;
                case ')': Add(FormTokenKind.Close, start, i); break;
                case '{': Add(FormTokenKind.Begin, start, i); break;
                case '}': Add(FormTokenKind.Finish, start, i); break;
                case '[': Add(FormTokenKind.ListOpen, start, i); break;
                case ']': Add(FormTokenKind.ListClose, start, i); break;
                case '|': Add(FormTokenKind.Bar, start, i); break;
                default: Add(FormTokenKind.Bad, start, i); break;
            }
        }

        FormToken end = new FormToken();
        end.Kind = FormTokenKind.End;
        end.Start = end.End = n;
        __tokens.Add(end);
    }

    ////////// ////////// ////////// ////////// //////////
    // The grammar

    private class StopException : Exception
    {
    }

    private FormToken Peek => __tokens[__at];
    private FormToken PeekAt(int ahead) => __tokens[Math.Min(__at + ahead, __tokens.Count - 1)];

    private FormToken Next()
    {
        FormToken t = __tokens[__at];
        if (t.Kind != FormTokenKind.End)
            __at++;

        return t;
    }

    private bool IsWord(FormToken t, string word) => t.Kind == FormTokenKind.Name && t.Text == word;

    private void Error(string message, int offset)
    {
        FormDiagnostic d = new FormDiagnostic();
        d.Message = message;
        d.Offset = offset;
        Where(__text, offset, out d.Line, out d.Column);
        __file.Errors.Add(d);
        throw new StopException();
    }

    private FormToken Expect(FormTokenKind kind, string what)
    {
        FormToken t = Peek;
        if (t.Kind != kind)
            Error("expected " + what, t.Start);

        return Next();
    }

    private int LineOf(int offset)
    {
        int line, column;
        Where(__text, offset, out line, out column);
        return line;
    }

    private void ReadFile()
    {
        try
        {
            if (IsWord(Peek, "namespace"))
            {
                Next();
                __file.Namespace = Expect(FormTokenKind.Name, "the name of the namespace").Text;
            }

            if (Peek.Kind == FormTokenKind.End)
                Error("expected \"form\"", Peek.Start);

            while (Peek.Kind != FormTokenKind.End)
                __file.Forms.Add(ReadForm());
        }
        catch (StopException)
        {
        }
    }

    private FormNode ReadForm()
    {
        FormToken keyword = Peek;
        if (!IsWord(keyword, "form"))
            Error("expected \"form\"", keyword.Start);

        Next();
        FormNode form = new FormNode();
        form.IsForm = true;
        form.Start = keyword.Start;
        form.Line = LineOf(keyword.Start);

        FormToken name = Expect(FormTokenKind.Name, "the name of the class");
        form.Name = name.Text;
        form.NameStart = name.Start;
        Expect(FormTokenKind.Colon, "\":\"");
        form.TypeName = Expect(FormTokenKind.Name, "the base class").Text;

        FormToken open = Expect(FormTokenKind.Begin, "\"{\"");
        form.BodyStart = open.Start;
        ReadMembers(form);
        FormToken close = Expect(FormTokenKind.Finish, "\"}\"");
        form.BodyEnd = close.End;
        form.End = close.End;
        return form;
    }

    // The members until the closing brace (it is not read).
    private void ReadMembers(FormNode owner)
    {
        while (Peek.Kind != FormTokenKind.Finish && Peek.Kind != FormTokenKind.End)
        {
            // key: value, or a node
            if (Peek.Kind == FormTokenKind.Name && PeekAt(1).Kind == FormTokenKind.Colon)
            {
                owner.Properties.Add(ReadProperty());
                continue;
            }

            FormNode child = ReadNode();
            child.Parent = owner;
            owner.Children.Add(child);
        }
    }

    private FormProperty ReadProperty()
    {
        FormToken key = Expect(FormTokenKind.Name, "the name of a property");
        Expect(FormTokenKind.Colon, "\":\"");

        FormProperty p = new FormProperty();
        p.Key = key.Text;
        p.KeyStart = key.Start;
        p.Start = key.Start;
        p.Line = LineOf(key.Start);
        p.Value = ReadValue();
        p.End = p.Value.End;
        return p;
    }

    private FormValue ReadValue()
    {
        FormToken t = Peek;
        FormValue v = new FormValue();
        v.Start = t.Start;

        switch (t.Kind)
        {
            case FormTokenKind.String:
                Next();
                v.Kind = FormValueKind.Text;
                v.End = t.End;
                break;

            case FormTokenKind.Embed:
                Next();
                v.Kind = FormValueKind.Code;
                v.End = t.End;
                break;

            case FormTokenKind.Color:
                Next();
                v.Kind = FormValueKind.Color;
                v.End = t.End;
                break;

            case FormTokenKind.Resource:
                Next();
                v.Kind = FormValueKind.Resource;
                v.End = t.End;
                break;

            case FormTokenKind.Dims:
                Next();
                v.Kind = FormValueKind.Size;
                v.End = t.End;
                break;

            case FormTokenKind.Number:
            {
                v.Kind = FormValueKind.Number;
                while (Peek.Kind == FormTokenKind.Number)
                {
                    FormToken n = Next();
                    FormValue item = new FormValue();
                    item.Kind = FormValueKind.Number;
                    item.Start = n.Start;
                    item.End = n.End;
                    item.Source = n.Text;
                    v.Items.Add(item);
                    v.End = n.End;
                }

                break;
            }

            case FormTokenKind.ListOpen:
            {
                Next();
                v.Kind = FormValueKind.List;
                while (Peek.Kind != FormTokenKind.ListClose && Peek.Kind != FormTokenKind.End)
                    v.Items.Add(ReadValue());

                v.End = Expect(FormTokenKind.ListClose, "\"]\"").End;
                break;
            }

            case FormTokenKind.Name:
            {
                v.Kind = FormValueKind.Names;
                while (true)
                {
                    FormToken n = Expect(FormTokenKind.Name, "a name");
                    FormValue item = new FormValue();
                    item.Kind = FormValueKind.Names;
                    item.Start = n.Start;
                    item.End = n.End;
                    item.Source = n.Text;
                    v.Items.Add(item);
                    v.End = n.End;

                    if (Peek.Kind != FormTokenKind.Bar)
                        break;

                    Next();
                }

                break;
            }

            default:
                Error("expected a value", t.Start);
                break;
        }

        v.Source = __text.Substring(v.Start, v.End - v.Start);
        return v;
    }

    private FormNode ReadNode()
    {
        FormToken type = Peek;
        if (type.Kind != FormTokenKind.Name)
            Error("expected the type of a control", type.Start);

        Next();
        FormNode node = new FormNode();
        node.TypeName = type.Text;
        node.Start = type.Start;
        node.Line = LineOf(type.Start);

        if (Peek.Kind == FormTokenKind.Name)
        {
            FormToken name = Next();
            node.Name = name.Text;
            node.NameStart = name.Start;
        }

        int end = type.End;

        if (Peek.Kind == FormTokenKind.Open)
        {
            FormToken open = Next();
            node.AttrsStart = open.Start;
            while (Peek.Kind != FormTokenKind.Close && Peek.Kind != FormTokenKind.End)
                node.Properties.Add(ReadProperty());

            FormToken close = Expect(FormTokenKind.Close, "\")\"");
            node.AttrsEnd = close.End;
            end = close.End;
        }

        if (Peek.Kind == FormTokenKind.Begin)
        {
            FormToken open = Next();
            node.BodyStart = open.Start;
            ReadMembers(node);
            FormToken close = Expect(FormTokenKind.Finish, "\"}\"");
            node.BodyEnd = close.End;
            end = close.End;
        }

        if (node.AttrsStart < 0 && node.BodyStart < 0)
            Error("a control needs ( ) or { }", Peek.Start);

        node.End = end;
        return node;
    }
}
