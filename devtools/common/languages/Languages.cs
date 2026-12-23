/*
 *  April.DevTools.Languages.dll
 *
 *  Languages: the languages that the IDE knows (C#, C, Visual Basic, JSON, XML, plain text), found by the extension of a file or by name.
 */

using System;
using System.Collections;

public static class Languages
{
    private static List<LanguageSupport>? __all;

    public static List<LanguageSupport> All
    {
        get
        {
            if (__all == null)
            {
                __all = new List<LanguageSupport>();
                __all.Add(new CSharpLanguage());
                __all.Add(MakeC());
                __all.Add(new VisualBasicLanguage());
                __all.Add(MakeJson());
                __all.Add(MakeXml());
                __all.Add(MakePlain());
            }

            return __all;
        }
    }

    public static LanguageSupport PlainText => ForName("text")!;

    // By name ("csharp"), without regard to case; null if there is none.
    public static LanguageSupport? ForName(string name)
    {
        string lower = name.ToLower();
        List<LanguageSupport> all = All;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Name.ToLower() == lower)
                return all[i];
        }

        return null;
    }

    // By the extension of a file (".cs"); null if there is none.
    public static LanguageSupport? ForExtension(string extension)
    {
        string lower = extension.ToLower();
        List<LanguageSupport> all = All;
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
    public static LanguageSupport ForPath(string path)
    {
        int dot = path.LastIndexOf('.');
        int slash = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
        if (dot > slash)
        {
            LanguageSupport? found = ForExtension(path.Substring(dot));
            if (found != null)
                return found;
        }

        return PlainText;
    }

    private static LanguageSupport MakeC()
    {
        LanguageSupport d = new LanguageSupport("c");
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
        d.BlockOpen = "{";
        d.BlockClose = "}";
        return d;
    }

    private static LanguageSupport MakeJson()
    {
        LanguageSupport d = new LanguageSupport("json");
        d.Extensions = new string[] { ".json" };
        d.AddKeywords("true false null");
        d.Strings.Add(new StringRule("\"", "\"", '\\', false));
        d.OperatorChars = "-:";
        d.PunctuationChars = "{}[],";
        return d;
    }

    private static LanguageSupport MakeXml()
    {
        LanguageSupport d = new LanguageSupport("xml");
        d.Extensions = new string[] { ".xml", ".project", ".solution", ".xaml", ".html", ".htm", ".csproj" };
        d.BlockCommentOpen = "<!--";
        d.BlockCommentClose = "-->";
        d.Strings.Add(new StringRule("\"", "\"", '\0', false));
        d.Strings.Add(new StringRule("'", "'", '\0', false));
        d.OperatorChars = "=/?";
        d.PunctuationChars = "<>";
        return d;
    }

    private static LanguageSupport MakePlain()
    {
        LanguageSupport d = new LanguageSupport("text");
        d.Extensions = new string[] { ".txt", ".md", ".log" };
        d.OperatorChars = "";
        d.PunctuationChars = "";
        return d;
    }
}
