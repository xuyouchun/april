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
                __all.Add(new CLanguage());
                __all.Add(new VisualBasicLanguage());
                __all.Add(new JsonLanguage());
                __all.Add(new XmlLanguage());
                __all.Add(new PlainTextLanguage());
            }

            return __all;
        }
    }

    // Adds a language that a library makes (ExternalLanguages): one of the same name takes its place.
    public static void Register(LanguageSupport language)
    {
        List<LanguageSupport> all = All;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Name.ToLower() == language.Name.ToLower())
            {
                all[i] = language;
                return;
            }
        }

        all.Add(language);
    }

    // The languages that can write the code beside a file of the language `kind` ("form", "res"), in the order of the list.
    public static List<LanguageSupport> CompanionLanguages(string kind)
    {
        List<LanguageSupport> found = new List<LanguageSupport>();
        List<LanguageSupport> all = All;
        for (int i = 0; i < all.Count; i++)
            if (all[i].SupportsCompanion(kind))
                found.Add(all[i]);

        return found;
    }

    // The code that is beside the file now (Form1.form.cs, else Form1.form.vb...): its path, "" when there is none.
    public static string FindCompanion(string path, string kind)
    {
        List<LanguageSupport> languages = CompanionLanguages(kind);
        for (int i = 0; i < languages.Count; i++)
        {
            string code = path + languages[i].CompanionExtension;
            if (System.IO.File.Exists(code))
                return code;
        }

        return "";
    }

    public static LanguageSupport PlainText => ForName("text")!;

    // The name that people read for a language of the compiler (cs: C#); the id when it is not known.
    public static string TitleOf(string id)
    {
        switch (id.ToLower())
        {
            case "cs": return "C#";
            case "vb": return "Visual Basic";
            case "c": return "C";
            case "lq": case "linq": return "Linq";
            case "lm": case "loom": return "Loom";
            default: return id;
        }
    }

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
}
