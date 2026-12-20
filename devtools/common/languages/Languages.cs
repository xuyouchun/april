/*
 *  April.DevTools.Languages.dll
 *
 *  Languages: the languages that the IDE knows (C#, C, Visual Basic, JSON, XML, plain text), found by the extension of a file or by name.
 */

import System;

using System;
using System.Collections;

public static class Languages
{
    private static List<LanguageDefinition>? __all;

    public static List<LanguageDefinition> All
    {
        get
        {
            if (__all == null)
            {
                __all = new List<LanguageDefinition>();
                __all.Add(MakeCSharp());
                __all.Add(MakeC());
                __all.Add(MakeVisualBasic());
                __all.Add(MakeJson());
                __all.Add(MakeXml());
                __all.Add(MakePlain());
            }

            return __all;
        }
    }

    public static LanguageDefinition PlainText => ForName("text")!;

    // By name ("csharp"), without regard to case; null if there is none.
    public static LanguageDefinition? ForName(string name)
    {
        string lower = name.ToLower();
        List<LanguageDefinition> all = All;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Name.ToLower() == lower)
                return all[i];
        }

        return null;
    }

    // By the extension of a file (".cs"); null if there is none.
    public static LanguageDefinition? ForExtension(string extension)
    {
        string lower = extension.ToLower();
        List<LanguageDefinition> all = All;
        for (int i = 0; i < all.Count; i++)
        {
            for (int k = 0; k < all[i].Extensions.Length; k++)
            {
                if (all[i].Extensions[k] == lower)
                    return all[i];
            }
        }

        return null;
    }

    // By the path of a file: its language, or plain text.
    public static LanguageDefinition ForPath(string path)
    {
        int dot = path.LastIndexOf('.');
        int slash = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
        if (dot > slash)
        {
            LanguageDefinition? found = ForExtension(path.Substring(dot));
            if (found != null)
                return found;
        }

        return PlainText;
    }

    private static LanguageDefinition MakeCSharp()
    {
        LanguageDefinition d = new LanguageDefinition("csharp");
        d.Extensions = new string[] { ".cs", ".csx" };
        d.AddKeywords("abstract as base break case catch checked class const continue default delegate do else enum event explicit extern false finally fixed for foreach goto if " +
                      "implicit in interface internal is lock namespace new null operator out override params private protected public readonly ref return sealed sizeof " +
                      "stackalloc static struct switch this throw true try typeof unchecked unsafe using virtual volatile while " +
                      "add alias and ascending async await by descending dynamic equals from get global group init into join let nameof not notnull on or orderby partial " +
                      "record remove required scoped select set unmanaged value var when where with yield " +
                      "import typedef extends");
        d.AddTypeNames("bool byte char decimal double float int long object sbyte short string uint ulong ushort void nint nuint " +
                       "Boolean Byte Char Decimal Double Int16 Int32 Int64 Object SByte Single String UInt16 UInt32 UInt64 Void Ptr");
        d.LineComments = new string[] { "//" };
        d.BlockCommentOpen = "/*";
        d.BlockCommentClose = "*/";
        d.Strings.Add(new StringRule("\"\"\"", "\"\"\"", '\0', true));
        d.Strings.Add(new StringRule("@\"", "\"", '\0', true));
        d.Strings.Add(new StringRule("$\"", "\"", '\\', false));
        d.Strings.Add(new StringRule("\"", "\"", '\\', false));
        d.Strings.Add(new StringRule("'", "'", '\\', false));
        d.PreprocessorPrefix = '#';
        return d;
    }

    private static LanguageDefinition MakeC()
    {
        LanguageDefinition d = new LanguageDefinition("c");
        d.Extensions = new string[] { ".c", ".h", ".cpp", ".hpp", ".cc" };
        d.AddKeywords("auto break case const continue default do else enum extern for goto if inline register restrict return sizeof static struct switch typedef union " +
                      "volatile while class namespace new delete template this public private protected virtual override nullptr true false try catch throw using");
        d.AddTypeNames("char double float int long short signed unsigned void bool size_t int8_t int16_t int32_t int64_t uint8_t uint16_t uint32_t uint64_t");
        d.LineComments = new string[] { "//" };
        d.BlockCommentOpen = "/*";
        d.BlockCommentClose = "*/";
        d.Strings.Add(new StringRule("\"", "\"", '\\', false));
        d.Strings.Add(new StringRule("'", "'", '\\', false));
        d.PreprocessorPrefix = '#';
        return d;
    }

    private static LanguageDefinition MakeVisualBasic()
    {
        LanguageDefinition d = new LanguageDefinition("visualbasic");
        d.CaseInsensitive = true;
        d.Extensions = new string[] { ".vb" };
        d.AddKeywords("addhandler and andalso as byref byval call case catch class const continue declare default delegate dim do each else elseif end enum event exit " +
                      "false finally for friend function get handles if implements imports in inherits interface is let like loop me mod module mustinherit mustoverride " +
                      "mybase myclass namespace narrowing new next not nothing notinheritable notoverridable of on operator option optional or orelse overloads overridable " +
                      "overrides paramarray partial private property protected public raiseevent readonly redim rem removehandler resume return select set shadows shared " +
                      "step stop structure sub synclock then throw to true try typeof using when while with withevents writeonly xor");
        d.AddTypeNames("boolean byte char date decimal double integer long object sbyte short single string uinteger ulong ushort");
        d.LineComments = new string[] { "'", "rem" };
        d.Strings.Add(new StringRule("\"", "\"", '\0', true));
        d.PreprocessorPrefix = '#';
        d.PunctuationChars = "(){}[],";
        return d;
    }

    private static LanguageDefinition MakeJson()
    {
        LanguageDefinition d = new LanguageDefinition("json");
        d.Extensions = new string[] { ".json" };
        d.AddKeywords("true false null");
        d.Strings.Add(new StringRule("\"", "\"", '\\', false));
        d.OperatorChars = "-:";
        d.PunctuationChars = "{}[],";
        return d;
    }

    private static LanguageDefinition MakeXml()
    {
        LanguageDefinition d = new LanguageDefinition("xml");
        d.Extensions = new string[] { ".xml", ".project", ".solution", ".xaml", ".html", ".htm", ".csproj" };
        d.BlockCommentOpen = "<!--";
        d.BlockCommentClose = "-->";
        d.Strings.Add(new StringRule("\"", "\"", '\0', false));
        d.Strings.Add(new StringRule("'", "'", '\0', false));
        d.OperatorChars = "=/?";
        d.PunctuationChars = "<>";
        return d;
    }

    private static LanguageDefinition MakePlain()
    {
        LanguageDefinition d = new LanguageDefinition("text");
        d.Extensions = new string[] { ".txt", ".md", ".log" };
        d.OperatorChars = "";
        d.PunctuationChars = "";
        return d;
    }
}
