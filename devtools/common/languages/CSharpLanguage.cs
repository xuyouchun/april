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
}
