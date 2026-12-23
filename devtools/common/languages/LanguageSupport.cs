/*
 *  April.DevTools.Languages.dll
 *
 *  LanguageSupport: what the IDE needs to know of a language: for the lexer the words, the comments, the strings; for the editor what differs between the languages (the
 *  imports, the generics, the indent, the places where a language is named). The IDE asks and does what is said: it does not look at the name of the language.
 *  Languages.cs has the ones of the IDE (a class for each that has its own behavior); a program can make more.
 */

using System;
using System.Collections;

// A kind of string: it starts with Open and ends with Close (the escape char hides the next char; a string that is not Multiline ends with its line).
public class StringRule
{
    public string Open;
    public string Close;
    public char Escape;
    public bool Multiline;

    public StringRule(string open, string close, char escape, bool multiline)
    {
        Open = open;
        Close = close;
        Escape = escape;
        Multiline = multiline;
    }
}

// The facts that a language tells (LanguageSupport.Describe).
public enum LanguageFact : int
{
    GenericMark = 0,        // argument: the count of the params of a generic type; the answer: its open params as the language writes them (`<,>`), "" when it has no generics
}

// The kinds of edit that a language makes (LanguageSupport.Edit).
public enum EditKind : int
{
    AddImport = 0,          // argument: a namespace; makes the text have its using (`using x;`, `Imports x`)
    NewLine,                // Enter at the caret (the selection is replaced): the new line with its indent, a closing line that goes back
    CharTyped,              // argument: the text that was typed (it is in the source, the caret is after it): what the language does then (a "}" goes to the indent of its "{")
}

// The places where a language is named (LanguageSupport.FindSite).
public enum LanguageSite : int
{
    None = 0,
    Block = 1,              // "<%x": a block (ends with "%>")
    Flag = 2,               // "``x": an expression of a language
    Using = 3,              // `using language x`: the languages of the file
    Namespace = 4,          // `using x`: language, static and the namespaces
    NamespaceOnly = 5,      // `using static x`, `using a = x`: the namespaces
}

// What an edit is asked for: the text, the caret, and what the editor can tell of it.
public class EditRequest
{
    public string Source;
    public int Position;                    // the caret (the start of the selection)
    public int SelectionLength;
    public string Argument = "";
    public string IndentUnit = "    ";      // what one level of indent is written as
    public Func<bool, int> IsCode = AllCode;   // whether an offset is code (not in a string or a comment); all is by default

    public EditRequest(string source, int position)
    {
        Source = source;
        Position = position;
    }

    private static bool AllCode(int offset)
    {
        return true;
    }

    public bool CodeAt(int offset)
    {
        return IsCode(offset);
    }
}

// What an edit changes: the changes (the offsets are of the source that was asked), and where the caret goes afterwards (in the text that is made; -1: it stays).
public class EditResult
{
    public List<SourceEdit> Edits = new List<SourceEdit>();
    public int Caret = -1;
}

// A change of a text: Length chars at Offset are replaced by Text.
public class SourceEdit
{
    public int Offset;
    public int Length;
    public string Text;

    public SourceEdit(int offset, int length, string text)
    {
        Offset = offset;
        Length = length;
        Text = text;
    }
}

public class LanguageSupport
{
    public string Name;
    public string[] Extensions = new string[0];             // with the dot: ".cs"
    public bool CaseInsensitive;

    public HashSet<string> Keywords = new HashSet<string>();
    public HashSet<string> TypeNames = new HashSet<string>();

    public string[] LineComments = new string[0];           // "//"
    public string BlockCommentOpen = "";                    // "/*"
    public string BlockCommentClose = "";                   // "*/"
    public List<StringRule> Strings = new List<StringRule>();

    public char PreprocessorPrefix;                         // '#': a line that starts with it (after spaces) is a directive; 0: none
    public string OperatorChars = "+-*/%=<>!&|^~?:.";
    public string PunctuationChars = "(){}[];,@";

    public LanguageSupport(string name)
    {
        Name = name;
    }

    // The words are given in one text, separated by spaces.
    public void AddKeywords(string words)
    {
        AddWords(Keywords, words);
    }

    public void AddTypeNames(string words)
    {
        AddWords(TypeNames, words);
    }

    private void AddWords(HashSet<string> set, string words)
    {
        string[] parts = words.Split(' ');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length > 0)
                set.Add(CaseInsensitive ? parts[i].ToLower() : parts[i]);
        }
    }

    public bool IsKeyword(string word) => Keywords.Contains(CaseInsensitive ? word.ToLower() : word);
    public bool IsTypeName(string word) => TypeNames.Contains(CaseInsensitive ? word.ToLower() : word);

    public bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_' || c == '$';
    public bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '$';

    ////////// ////////// ////////// ////////// //////////
    // Blocks and indent

    public string BlockOpen = "";           // the sign that opens a block of code ("{"), one char; "" when the language has no such sign
    public string BlockClose = "";          // the sign that closes it ("}")

    // Whether the new line after this text (the line up to the caret, without the end spaces) is one level deeper.
    protected virtual bool OpensBlock(string before)
    {
        return BlockOpen.Length > 0 && before.EndsWith(BlockOpen);
    }

    // Whether the line (without the spaces around it) closes a block: when Enter is typed after it, it goes one level back.
    protected virtual bool ClosesBlock(string line)
    {
        return false;
    }

    // Enter: the new line has the indent of this one, one level more where a block opens (and the sign that closes it, when it follows, goes to its own line).
    protected EditResult NewLineEdit(EditRequest r)
    {
        EditResult result = new EditResult();
        string source = r.Source;
        int position = r.Position;
        int end = position + r.SelectionLength;
        int lineStart = position == 0 ? 0 : source.LastIndexOf('\n', position - 1) + 1;
        string text = source.Substring(lineStart, position - lineStart);

        int n = 0;
        while (n < text.Length && (text[n] == ' ' || text[n] == '\t'))
            n++;

        string indent = text.Substring(0, n);
        string before = text.TrimEnd();
        string unit = r.IndentUnit;

        // A line that closes a block goes back one level (the indent of its body was typed).
        int offset = position;
        string head = "";
        if (ClosesBlock(before.Trim()) && unit.Length > 0 && indent.EndsWith(unit))
        {
            indent = indent.Substring(0, indent.Length - unit.Length);
            offset = lineStart;
            head = indent + text.Substring(n);
        }

        string next = OpensBlock(before) ? indent + unit : indent;
        bool closing = OpensBlock(before) && BlockClose.Length > 0 && end < source.Length && source[end] == BlockClose[0];
        string written = head + "\n" + next + (closing ? "\n" + indent : "");
        result.Edits.Add(new SourceEdit(offset, end - offset, written));
        result.Caret = offset + head.Length + 1 + next.Length;
        return result;
    }

    // A sign that closes a block goes to the indent of the line that opens it, when it is the first on its line.
    protected EditResult CharTypedEdit(EditRequest r)
    {
        EditResult result = new EditResult();
        string source = r.Source;
        int at = r.Position - 1;
        if (BlockClose.Length == 0 || r.Argument != BlockClose || at < 0 || source[at] != BlockClose[0] || !r.CodeAt(at))
            return result;

        int lineStart = at == 0 ? 0 : source.LastIndexOf('\n', at - 1) + 1;
        string before = source.Substring(lineStart, at - lineStart);
        if (before.Trim().Length != 0)
            return result;

        int depth = 1;
        int opener = -1;
        for (int i = at - 1; i >= 0; i--)
        {
            char c = source[i];
            if ((c != BlockOpen[0] && c != BlockClose[0]) || !r.CodeAt(i))
                continue;

            depth += c == BlockClose[0] ? 1 : -1;
            if (depth == 0)
            {
                opener = i;
                break;
            }
        }

        if (opener < 0)
            return result;

        int openerLine = opener == 0 ? 0 : source.LastIndexOf('\n', opener - 1) + 1;
        int k = openerLine;
        while (k < source.Length && (source[k] == ' ' || source[k] == '\t'))
            k++;

        string wanted = source.Substring(openerLine, k - openerLine);
        if (wanted == before)
            return result;

        result.Edits.Add(new SourceEdit(lineStart, before.Length, wanted));
        result.Caret = r.Position + wanted.Length - before.Length;
        return result;
    }

    ////////// ////////// ////////// ////////// //////////
    // The places where a language is named

    public string LanguageWord = "";        // the words before the name of a language in the head of a file (`using language `); "" when the language has none
    public string NamespaceWord = "";       // the word before a namespace (`using `)
    public string StaticWord = "";          // the word after it that says a type is used (`static`); "" when the language has none

    // Where a language is named at the caret: the place, and where the name starts (the name is the text up to the caret). None: it is not a place of a language.
    public virtual LanguageSite FindSite(EditRequest r, out int start)
    {
        string t = r.Source;
        int caret = r.Position;
        start = caret;
        while (start > 0 && (char.IsLetterOrDigit(t[start - 1]) || t[start - 1] == '_' || t[start - 1] == '.'))
            start--;

        if (start >= 2 && t[start - 1] == '%' && t[start - 2] == '<' && r.CodeAt(start - 2))
            return LanguageSite.Block;

        if (start >= 2 && t[start - 1] == '`' && t[start - 2] == '`' && (start < 3 || t[start - 3] != '`') && r.CodeAt(start - 2))
            return LanguageSite.Flag;

        int lineStart = start == 0 ? 0 : t.LastIndexOf('\n', start - 1) + 1;
        string head = t.Substring(lineStart, start - lineStart).TrimStart();
        if (CaseInsensitive)
            head = head.ToLower();

        if (LanguageWord.Length > 0 && head.StartsWith(LanguageWord))
        {
            string rest = head.Substring(LanguageWord.Length).Trim();
            if (rest.Length == 0 || (rest.EndsWith("=") && rest.IndexOf(' ') > 0 && rest.IndexOf('(') < 0 && rest.IndexOf(';') < 0))
                return LanguageSite.Using;
        }
        else if (NamespaceWord.Length > 0 && head.StartsWith(NamespaceWord))
        {
            string rest = head.Substring(NamespaceWord.Length).Trim();
            if (rest.Length == 0)
                return LanguageSite.Namespace;

            if ((StaticWord.Length > 0 && rest == StaticWord) || (rest.EndsWith("=") && rest.IndexOf('(') < 0 && rest.IndexOf(';') < 0 && !rest.StartsWith("language")))
                return LanguageSite.NamespaceOnly;
        }

        return LanguageSite.None;
    }

    ////////// ////////// ////////// ////////// //////////
    // What differs between the languages when the code is edited. The IDE asks the language and does what it says: it does not look at the name of the language.

    public string[] ImportWords = new string[0];            // a line that starts with one of them is an import (`using `, `Imports `)
    public string[] ImportSkips = new string[0];            // an import line that starts with one of them is not a plain import: it is no place to write the new one after (`using static `)

    // A fact of the language, as text; "" when the language has none (see LanguageFact for the argument).
    public virtual string Describe(LanguageFact fact, string argument)
    {
        return "";
    }

    // The changes of the text that a kind of edit makes in this language (none when the language has no such edit).
    public virtual EditResult Edit(EditKind kind, EditRequest request)
    {
        switch (kind)
        {
            case EditKind.NewLine:
                return NewLineEdit(request);

            case EditKind.CharTyped:
                return CharTypedEdit(request);

            default:
                return new EditResult();
        }
    }

    // Writes `statement` among the imports at the head of the source (nothing when the source has it): the language gives its words and its comments, the walk is the same.
    protected EditResult AddImportEdit(string source, string statement)
    {
        EditResult result = new EditResult();
        List<SourceEdit> edits = result.Edits;
        string[] lines = source.Split('\n');
        string wanted = Squeeze(statement);
        int insertAt = 0;
        bool inComment = false;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (inComment)
            {
                inComment = !(BlockCommentClose.Length > 0 && line.Contains(BlockCommentClose));
                continue;
            }

            if (line.Length == 0 || IsCommentLine(line) || (PreprocessorPrefix != '\0' && line[0] == PreprocessorPrefix))
                continue;

            if (BlockCommentOpen.Length > 0 && line.StartsWith(BlockCommentOpen))
            {
                inComment = !line.Contains(BlockCommentClose);
                continue;
            }

            string word = CaseInsensitive ? line.ToLower() : line;
            if (StartsWithAny(word, ImportWords))
            {
                if (Squeeze(line) == wanted)
                    return result;

                if (!StartsWithAny(word, ImportSkips))
                    insertAt = i + 1;

                continue;
            }

            break;
        }

        int offset = 0;
        string text;
        if (insertAt >= lines.Length)
        {
            offset = source.Length;
            text = (source.Length > 0 && source[source.Length - 1] != '\n' ? "\n" : "") + statement + "\n";
        }
        else
        {
            for (int i = 0; i < insertAt; i++)
                offset += lines[i].Length + 1;

            text = statement + "\n";
        }

        edits.Add(new SourceEdit(offset, 0, text));
        result.Caret = -1;
        return result;
    }

    private bool IsCommentLine(string line)
    {
        string text = CaseInsensitive ? line.ToLower() : line;
        for (int i = 0; i < LineComments.Length; i++)
        {
            string c = LineComments[i];
            if (c.Length == 0 || !text.StartsWith(c))
                continue;

            // A comment that is a word (`rem`) ends there: `remove` is not one.
            bool isWord = IsIdentifierPart(c[c.Length - 1]);
            if (!isWord || text.Length == c.Length || !IsIdentifierPart(text[c.Length]))
                return true;
        }

        return false;
    }

    private static bool StartsWithAny(string text, string[] words)
    {
        for (int i = 0; i < words.Length; i++)
        {
            if (text.StartsWith(words[i]))
                return true;
        }

        return false;
    }

    private static string Squeeze(string text)
    {
        return text.Replace(" ", "").Replace("\t", "").ToLower();
    }
}
