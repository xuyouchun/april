/*
 *  April.DevTools.Languages.dll
 *
 *  VisualBasicLanguage: the language of the IDE for Visual Basic: its words, and what is different in it when the code is edited.
 */

using System;
using System.Collections;

public class VisualBasicLanguage : LanguageSupport
{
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
}
