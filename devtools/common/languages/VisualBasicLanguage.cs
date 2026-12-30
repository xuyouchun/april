/*
 *  April.DevTools.Languages.dll
 *
 *  VisualBasicLanguage: the language of the IDE for Visual Basic: its words, and what is different in it when the code is edited.
 */

using System;
using System.Collections;

public class VisualBasicLanguage : LanguageSupport
{
    // The names of the types that the compiler tells, as Visual Basic writes them.
    private static Dictionary<string, string> __aliases = new Dictionary<string, string>();

    static VisualBasicLanguage()
    {
        string[] pairs = new string[] { "Int8=SByte", "UInt8=Byte", "Int16=Short", "UInt16=UShort", "Int32=Integer", "UInt32=UInteger", "Int64=Long", "UInt64=ULong" };
        for (int i = 0; i < pairs.Length; i++)
        {
            int eq = pairs[i].IndexOf('=');
            __aliases[pairs[i].Substring(0, eq)] = pairs[i].Substring(eq + 1);
        }
    }

    // `List<Int32>` is `List(Of Integer)`, `Int32[]` is `Integer()`.
    protected override string TypeText(string type)
    {
        return MapWords(type, __aliases).Replace("<", "(Of ").Replace(">", ")").Replace("[]", "()");
    }

    // `ByRef value As Integer`
    protected override string ParameterText(string[] p)
    {
        string mode = p[2] == "ref" || p[2] == "out" ? "ByRef " : (p[2] == "params" ? "ParamArray " : "");
        return mode + p[0] + " As " + TypeText(p[1]);
    }

    // `Shared Sub Write`, `Function Twice`: what comes after the params is ` As Integer`.
    protected override string MethodHead(SymbolInfo s)
    {
        return (s.IsStatic ? "Shared " : "") + (s.Type == "Void" || s.Type.Length == 0 ? "Sub " : "Function ") + s.Name;
    }

    protected override string MethodTail(SymbolInfo s)
    {
        return s.Type == "Void" || s.Type.Length == 0 ? "" : " As " + TypeText(s.Type);
    }

    // `Size As Integer`
    protected override string ValueText(SymbolInfo s)
    {
        return (s.IsStatic ? "Shared " : "") + s.Name + (s.Type.Length > 0 ? " As " + TypeText(s.Type) : "");
    }

    protected override string TypeKindWord(char kind)
    {
        return kind == 's' ? "Structure" : (kind == 'i' ? "Interface" : (kind == 'e' ? "Enum" : "Class"));
    }

    // The words of vb as they are written: a capital first, and the capitals inside the words that are two (`ByRef`, `AndAlso`, `ReadOnly`, `UInteger`).
    private static readonly string[] __spelled = new string[] {
        "AddHandler", "AndAlso", "ByRef", "ByVal", "ElseIf", "MustInherit", "MustOverride", "MyBase", "MyClass", "NotInheritable", "NotOverridable", "OrElse",
        "ParamArray", "RaiseEvent", "ReadOnly", "ReDim", "RemoveHandler", "SByte", "SyncLock", "TypeOf", "UInteger", "ULong", "UShort", "WithEvents", "WriteOnly",
        "IsNot", "DirectCast", "TryCast", "CType", "AddressOf", "GetType", "EndIf" };

    public override string WordText(string word)
    {
        if (word.Length == 0)
            return word;

        for (int i = 0; i < __spelled.Length; i++)
        {
            if (__spelled[i].ToLower() == word.ToLower())
                return __spelled[i];
        }

        return char.ToUpper(word[0]) + word.Substring(1).ToLower();
    }

    public override string DescribeKeyword(string word, string[] titles)
    {
        return "Keyword " + word + "\n" + (titles.Length == 1 ? "A keyword of " + titles[0] + "." : "A keyword of the languages " + string.Join(", ", titles) + ".");
    }

    public VisualBasicLanguage() : base("visualbasic")
    {
        CaseInsensitive = true;
        Extensions = new string[] { ".vb" };
        AddKeywords("addhandler and andalso as byref byval call case catch class const continue declare default delegate dim do each else elseif end enum event exit " +
                  "false finally for friend function get handles if implements imports in inherits interface is let like loop me mod module mustinherit mustoverride " +
                  "mybase myclass namespace narrowing new next not nothing notinheritable notoverridable of on operator option optional or orelse overloads overridable " +
                  "overrides paramarray partial private property protected public raiseevent readonly redim rem removehandler resume return select set shadows shared " +
                  "step stop structure sub synclock then throw to true try typeof using when while with withevents writeonly xor");
        AddTypeNames("boolean byte char date decimal double integer long object sbyte short single string uinteger ulong ushort");
        LineComments = new string[] { "'", "rem" };
        Strings.Add(new StringRule("\"", "\"", '\0', true));
        PreprocessorPrefix = '#';
        PunctuationChars = "(){}[],";
        ImportWords = new string[] { "imports " };
        ImportSkips = new string[] { "imports language " };
        LanguageWord = "imports language ";
        NamespaceWord = "imports ";
    }

    public override string Describe(LanguageFact fact, string argument)
    {
        if (fact == LanguageFact.GenericMark)
            return "(Of " + "".PadLeft(int.Parse(argument) - 1, ',') + ")";

        return "";
    }

    public override EditResult Edit(EditKind kind, EditRequest request)
    {
        if (kind == EditKind.AddImport)
            return AddImportEdit(request.Source, "Imports " + request.Argument);

        return base.Edit(kind, request);
    }

    // The words that start a statement that has an `End` (or `Next`, `Loop`) and a body of its own.
    private static readonly string[] __blocks = new string[] {
        "class", "module", "structure", "interface", "enum", "namespace", "sub", "function", "operator", "do", "try", "with", "select", "synclock", "using", "while", "for",
        "get", "set", "addhandler", "removehandler", "else", "catch", "finally" };

    private static readonly string[] __modifiers = new string[] {
        "public", "private", "protected", "friend", "shared", "overrides", "overridable", "notoverridable", "overloads", "shadows", "partial", "mustinherit", "notinheritable",
        "shadows", "static", "async", "iterator", "readonly", "writeonly", "default" };

    private static readonly string[] __closers = new string[] { "end", "next", "loop", "else", "elseif", "catch", "finally", "wend" };

    private static string[] Words(string line)
    {
        return line.ToLower().Split(new char[] { ' ', '	', '(' }, StringSplitOptions.RemoveEmptyEntries);
    }

    private static bool Has(string[] list, string word)
    {
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] == word)
                return true;
        }

        return false;
    }

    // A statement that has a body: its first word, after the modifiers (a `MustOverride` method has none; an `If` has it when `Then` ends the line).
    protected override bool OpensBlock(string before)
    {
        string[] words = Words(before);
        int i = 0;
        while (i < words.Length && Has(__modifiers, words[i]))
            i++;

        if (i >= words.Length || words[i].StartsWith("'"))
            return false;

        for (int k = 0; k < i; k++)
        {
            if (words[k] == "mustoverride")
                return false;
        }

        if (Has(words, "mustoverride"))
            return false;

        string first = words[i];
        if (first == "if" || first == "elseif")
            return words[words.Length - 1] == "then";

        return Has(__blocks, first);
    }

    // `End Sub`, `Next`, `Loop`, `Else`: the line goes back one level (the body was indented).
    protected override bool ClosesBlock(string line)
    {
        string[] words = Words(line);
        return words.Length > 0 && Has(__closers, words[0]);
    }

    public override string ItemGroupTitle => "Visual Basic Items";

    public override string ProjectKey => "vb";
    public override string ProjectTitle => "Visual Basic";
    public override string ProjectDescription => "Visual Basic as a main language (.vb files)";

    public override List<string> GetProjectKinds()
    {
        List<string> kinds = new List<string>();
        kinds.Add(ProjectKinds.Console);
        kinds.Add(ProjectKinds.Forms);
        kinds.Add(ProjectKinds.Library);
        kinds.Add(ProjectKinds.Empty);
        return kinds;
    }

    public override void FinishProject(ProjectFinish project)
    {
        switch (project.Kind)
        {
            case "console":
                project.Add("Program.vb", project.Fill("Imports Package System\nImports System\n\nModule Program\n    <EntryPoint>\n    Public Function Main(args As String()) As Integer\n        Console.WriteLine(\"Hello, April!\")\n        Return 0\n    End Function\nEnd Module\n"));
                break;

            case "forms":
                project.Imports.Add("System.Forms");
                project.Imports.Add("System.Resources");
                project.Patterns.Add("*.form");
                project.Patterns.Add("*.res");
                project.Add("MainForm.form", project.FormLayout);
                project.Add("MainForm.form.vb", "Imports Package System\nImports Package System.Forms\nImports System\nImports System.Forms\n\nPartial Public Class MainForm\nEnd Class\n");
                project.Add("MainForm.form.res", ProjectFinish.FormResources);
                project.Add("Program.vb", project.Fill("Imports Package System\nImports Package System.Forms\nImports System\nImports System.Forms\n\nModule Program\n    <EntryPoint>\n    Public Function Main(args As String()) As Integer\n        If Not Application.Initialize(\"$name$\") Then\n            Console.WriteLine(\"$name$: cannot start (no window system)\")\n            Return 1\n        End If\n\n"
                    + "        Application.Run(New MainForm())\n        Return 0\n    End Function\nEnd Module\n"));
                break;

            case "library":
                project.Add("Class1.vb", project.Fill("Imports Package System\nImports System\n\nPublic Class Class1\n    Public Function Greeting() As String\n        Return \"Hello from $name$\"\n    End Function\nEnd Class\n"));
                break;
        }
    }

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        list.Add(new ItemTemplate("class", "Class", "An empty class declaration.", "Code", "Class1.vb"));
        list.Add(new ItemTemplate("module", "Module", "A module: its members are shared.", "Code", "Module1.vb"));
        list.Add(new ItemTemplate("interface", "Interface", "An empty interface declaration.", "Code", "Interface1.vb"));
        list.Add(new ItemTemplate("structure", "Structure", "An empty structure declaration.", "Code", "Structure1.vb"));
        list.Add(new ItemTemplate("enum", "Enum", "An empty enumeration.", "Code", "Enum1.vb"));
        list.Add(new ItemTemplate("code-file", "Code File", "An empty Visual Basic file.", "Code", "File1.vb"));
        return list;
    }

    public override List<ItemFile> CreateItem(ItemRequest request)
    {
        string name = ItemText.WithoutExtension(request.Name.Trim(), ".vb");
        string id = ItemText.Identifier(name);
        string kind;
        switch (request.TemplateId)
        {
            case "class": kind = "Public Class"; break;
            case "module": kind = "Public Module"; break;
            case "interface": kind = "Public Interface"; break;
            case "structure": kind = "Public Structure"; break;
            case "enum": kind = "Public Enum"; break;
            case "code-file": kind = ""; break;
            default: return new List<ItemFile>();
        }

        string text = "";
        if (kind.Length > 0)
        {
            string end = kind.Substring(kind.IndexOf(' ') + 1);
            text = "Namespace " + ItemText.Namespace(request.Context) + "\n\n    " + kind + " " + id + "\n    End " + end + "\n\nEnd Namespace\n";
        }

        List<ItemFile> files = new List<ItemFile>();
        files.Add(new ItemFile(name + ".vb", text));
        return files;
    }

    ////////// ////////// ////////// ////////// //////////
    // Code beside the file of another language

    public override bool SupportsCompanion(string kind)
    {
        switch (kind)
        {
            case "form":
            case "res":
                return true;
        }

        return false;
    }

    public override CompanionCode? CreateCompanion(CompanionRequest request)
    {
        if (!SupportsCompanion(request.Kind))
            return null;

        string imports = request.Kind == "form" ? "Imports System\nImports System.Forms\n" : "Imports System\nImports System.Drawing\nImports System.Resources\n";
        // (the classes are in the namespace: one level more)
        bool spaced = request.Namespace.Length > 0;
        string classes = PartialClass(request.Types, 0, spaced ? 1 : 0);
        if (spaced)
            classes = "Namespace " + request.Namespace + "\n\n" + classes + "\nEnd Namespace\n";

        return new CompanionCode(imports + "\n" + classes);
    }

    // The classes as partial ones, each in the one before; a static class is a NotInheritable one (Visual Basic has no static class).
    private static string PartialClass(List<CompanionType> types, int index, int level)
    {
        string indent = "";
        for (int i = 0; i < level; i++)
            indent += "    ";

        string head = indent + "Partial Public " + (types[index].IsStatic ? "NotInheritable " : "") + "Class " + types[index].Name + "\n";
        string inner = index + 1 < types.Count ? PartialClass(types, index + 1, level + 1) : "";
        return head + inner + indent + "End Class\n";
    }

    public override string AddEventHandler(string code, string handler)
    {
        if (code.IndexOf(handler + "(") >= 0)
            return code;

        string nl = code.IndexOf("\r\n") >= 0 ? "\r\n" : "\n";
        int end = code.LastIndexOf("End Class");
        if (end < 0)
            return code;

        return code.Substring(0, end) + "    Sub " + handler + "()" + nl + "    End Sub" + nl + code.Substring(end);
    }
}
