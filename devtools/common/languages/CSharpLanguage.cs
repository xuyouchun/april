/*
 *  April.DevTools.Languages.dll
 *
 *  CSharpLanguage: the language of the IDE for C#: its words, and what is different in it when the code is edited.
 */

using System;
using System.Collections;

public class CSharpLanguage : LanguageSupport
{
    // The names of the types that the compiler tells, as C# writes them.
    private static Dictionary<string, string> __aliases = new Dictionary<string, string>();

    static CSharpLanguage()
    {
        string[] pairs = new string[] { "Void=void", "Int8=sbyte", "UInt8=byte", "SByte=sbyte", "Byte=byte", "Int16=short", "UInt16=ushort", "Int32=int", "UInt32=uint", "Int64=long",
                                        "UInt64=ulong", "Boolean=bool", "Char=char", "String=string", "Object=object", "Single=float", "Double=double", "Decimal=decimal" };
        for (int i = 0; i < pairs.Length; i++)
        {
            int eq = pairs[i].IndexOf('=');
            __aliases[pairs[i].Substring(0, eq)] = pairs[i].Substring(eq + 1);
        }
    }

    protected override string TypeText(string type)
    {
        return MapWords(type, __aliases);
    }

    public CSharpLanguage() : base("csharp")
    {
        Extensions = new string[] { ".cs", ".csx" };
        AddKeywords("abstract as base break case catch checked class const continue default delegate do else enum event explicit extern false finally fixed for foreach goto if " +
                  "implicit in interface internal is lock namespace new null operator out override params private protected public readonly ref return sealed sizeof " +
                  "stackalloc static struct switch this throw true try typeof unchecked unsafe using virtual volatile while " +
                  "add alias and ascending async await by descending dynamic equals from get global group init into join let nameof not notnull on or orderby partial " +
                  "record remove required scoped select set unmanaged value var when where with yield " +
                  "import typedef extends");
        AddTypeNames("bool byte char decimal double float int long object sbyte short string uint ulong ushort void nint nuint " +
                   "Boolean Byte Char Decimal Double Int16 Int32 Int64 Object SByte Single String UInt16 UInt32 UInt64 Void Ptr");
        LineComments = new string[] { "//" };
        BlockCommentOpen = "/*";
        BlockCommentClose = "*/";
        Strings.Add(new StringRule("\"\"\"", "\"\"\"", '\0', true));
        Strings.Add(new StringRule("@\"", "\"", '\0', true));
        Strings.Add(new StringRule("$\"", "\"", '\\', false));
        Strings.Add(new StringRule("\"", "\"", '\\', false));
        Strings.Add(new StringRule("'", "'", '\\', false));
        PreprocessorPrefix = '#';
        ImportWords = new string[] { "using ", "import " };
        ImportSkips = new string[] { "using static ", "using language " };
        BlockOpen = "{";
        BlockClose = "}";
        LanguageWord = "using language ";
        NamespaceWord = "using ";
        StaticWord = "static";
    }

    public override string Describe(LanguageFact fact, string argument)
    {
        if (fact == LanguageFact.GenericMark)
            return "<" + "".PadLeft(int.Parse(argument) - 1, ',') + ">";

        return "";
    }

    public override EditResult Edit(EditKind kind, EditRequest request)
    {
        if (kind == EditKind.AddImport)
            return AddImportEdit(request.Source, "using " + request.Argument + ";");

        return base.Edit(kind, request);
    }

    public override string ItemGroupTitle => "C# Items";

    public override string ProjectKey => "csharp";
    public override string ProjectTitle => "C#";
    public override string ProjectDescription => "The main language: C# with the words of april";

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
                project.Add("Program.cs", project.Fill("using System;\n\npublic static class Program\n{\n    [EntryPoint]\n    public static int Main(string[] args)\n    {\n        Console.WriteLine(\"Hello, April!\");\n        return 0;\n    }\n}\n"));
                break;

            case "forms":
                project.Imports.Add("System.Forms");
                project.Imports.Add("System.Resources");
                project.Patterns.Add("*.form");
                project.Patterns.Add("*.res");
                project.Add("MainForm.form", project.FormLayout);
                project.Add("MainForm.form.cs", "using System;\nusing System.Forms;\n\npublic partial class MainForm\n{\n}\n");
                project.Add("MainForm.form.res", ProjectFinish.FormResources);
                project.Add("Program.cs", project.Fill("using System;\nusing System.Forms;\n\npublic static class Program\n{\n    [EntryPoint]\n    public static int Main(string[] args)\n    {\n        if (!Application.Initialize(\"$name$\"))\n        {\n            Console.WriteLine(\"$name$: cannot start (no window system)\");\n            return 1;\n        }\n\n"
                    + "        Application.Run(new MainForm());\n        return 0;\n    }\n}\n"));
                break;

            case "library":
                project.Add("Class1.cs", project.Fill("using System;\n\npublic class Class1\n{\n    public string Greeting()\n    {\n        return \"Hello from $name$\";\n    }\n}\n"));
                break;
        }
    }

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        list.Add(new ItemTemplate("class", "Class", "An empty class declaration.", "Code", "Class1.cs"));
        list.Add(new ItemTemplate("interface", "Interface", "An empty interface declaration.", "Code", "Interface1.cs"));
        list.Add(new ItemTemplate("struct", "Struct", "An empty struct declaration.", "Code", "Struct1.cs"));
        list.Add(new ItemTemplate("enum", "Enum", "An empty enumeration.", "Code", "Enum1.cs"));
        list.Add(new ItemTemplate("static-class", "Static Class", "A class that has static members only.", "Code", "StaticClass1.cs"));
        list.Add(new ItemTemplate("code-file", "Code File", "An empty C# file.", "Code", "File1.cs"));
        return list;
    }

    public override List<ItemFile> CreateItem(ItemRequest request)
    {
        string name = ItemText.WithoutExtension(request.Name.Trim(), ".cs");
        string id = ItemText.Identifier(name);
        string kind;
        switch (request.TemplateId)
        {
            case "class": kind = "public class"; break;
            case "interface": kind = "public interface"; break;
            case "struct": kind = "public struct"; break;
            case "enum": kind = "public enum"; break;
            case "static-class": kind = "public static class"; break;
            case "code-file": kind = ""; break;
            default: return new List<ItemFile>();
        }

        string text = "";
        if (kind.Length > 0)
            text = "namespace " + ItemText.Namespace(request.Context) + ";\n\n" + kind + " " + id + "\n{\n}\n";

        List<ItemFile> files = new List<ItemFile>();
        files.Add(new ItemFile(name + ".cs", text));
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

        string usings = request.Kind == "form" ? "using System;\nusing System.Forms;\n" : "using System;\nusing System.Drawing;\nusing System.Resources;\n";
        string space = request.Namespace.Length > 0 ? "namespace " + request.Namespace + ";\n\n" : "";
        return new CompanionCode(usings + "\n" + space + PartialClass(request.Types, 0));
    }

    // The classes as partial ones, each in the one before (public partial class A { public static partial class B { } }).
    private static string PartialClass(List<CompanionType> types, int level)
    {
        string indent = "";
        for (int i = 0; i < level; i++)
            indent += "    ";

        string head = indent + "public " + (types[level].IsStatic ? "static " : "") + "partial class " + types[level].Name + "\n" + indent + "{\n";
        string inner = level + 1 < types.Count ? PartialClass(types, level + 1) : "";
        return head + inner + indent + "}\n";
    }

    public override string AddEventHandler(string code, string handler)
    {
        if (code.IndexOf(handler + "(") >= 0)
            return code;

        string nl = code.IndexOf("\r\n") >= 0 ? "\r\n" : "\n";
        int close = code.LastIndexOf('}');
        if (close < 0)
            return code;

        // the closing bracket of the class: the method goes before it
        int at = close;
        while (at > 0 && (code[at - 1] == ' ' || code[at - 1] == '\t'))
            at--;

        return code.Substring(0, at) + nl + "    void " + handler + "()" + nl + "    {" + nl + "    }" + nl + code.Substring(at);
    }
}
