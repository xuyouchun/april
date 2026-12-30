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

// A thing that the editor describes (a member, a type): what the compiler says of it, as data; the language writes it the way its code does.
public class SymbolInfo
{
    public string Kind = "";                                    // method, field, property, event, type
    public string Name = "";
    public string Type = "";                                    // the type of a field or a property, the return type of a method (the compiler's names: Int32)
    public List<string[]> Parameters = new List<string[]>();    // {name, type, mode}: the mode is ref, out, params or empty
    public bool IsStatic;
    public char TypeKind = 'c';                                 // of a type: c class, s struct, i interface, e enum
    public string Namespace = "";                               // of a type
    public int Generics;                                        // of a type: the count of the generic params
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

    // How a keyword or a type name of the language is written when it is offered (the words are kept in lower case when the language has no case): `Public`, `ByRef`.
    public virtual string WordText(string word) => word;

    // Whether the words that the lexer says are keywords are always keywords (the compiler does not say which words of the file are, as it does for C#).
    public virtual bool TrustLexer => false;

    // Whether the words of the text are offered when a name is written (false: the names are new ones, only the keywords help; the language `res`).
    public virtual bool OffersWords => true;

    // A language that tells more of the words than the lexer does (a word is a type or a name by the place it is at in the line) changes the kinds of the tokens of the line
    // that start at `first` in the list.
    public virtual void ClassifyLine(string line, List<Token> tokens, int first)
    {
    }

    public bool IsKeyword(string word) => Keywords.Contains(CaseInsensitive ? word.ToLower() : word);
    public bool IsTypeName(string word) => TypeNames.Contains(CaseInsensitive ? word.ToLower() : word);

    // Whether two names are the same name in the language (a language that does not tell `Ok` from `ok` says so here).
    public virtual bool SameName(string a, string b) => CaseInsensitive ? a.ToLower() == b.ToLower() : a == b;

    // Whether the text can be the name of a variable in the language: an identifier that is not a keyword.
    public virtual bool IsValidName(string text)
    {
        if (text.Length == 0 || !IsIdentifierStart(text[0]) || IsKeyword(text))
            return false;

        for (int i = 1; i < text.Length; i++)
            if (!IsIdentifierPart(text[i]))
                return false;

        return true;
    }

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

    // The indent of the line that opens the block that the line at `lineStart` closes: the lines before it are read from the end, a line that closes one makes the
    // search go one block further out (a line that opens and closes, `Else`, is not counted). Null when it is not found.
    private string OpenerIndent(string source, int lineStart)
    {
        int depth = 1;
        int end = lineStart - 1;       // the end of the line before (its "\n")
        for (int count = 0; end >= 0 && count < 5000; count++)
        {
            int start = end == 0 ? 0 : source.LastIndexOf('\n', end - 1) + 1;
            string line = source.Substring(start, end - start).TrimEnd('\r');
            string trimmed = line.Trim();

            if (trimmed.Length > 0)
            {
                bool closes = ClosesBlock(trimmed);
                bool opens = OpensBlock(trimmed);
                if (closes && !opens)
                    depth++;
                else if (opens && !closes)
                    depth--;

                if (depth == 0)
                {
                    int k = 0;
                    while (k < line.Length && (line[k] == ' ' || line[k] == '\t'))
                        k++;

                    return line.Substring(0, k);
                }
            }

            end = start - 1;
        }

        return null;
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

        // A line that closes a block has the indent of the line that opens it (when it was typed in the indent of the body it goes back to it; when it is there
        // already, it stays: every Enter after `End Sub` does not move it again).
        int offset = position;
        string head = "";
        if (ClosesBlock(before.Trim()))
        {
            string opener = OpenerIndent(source, lineStart);
            if (opener == null && unit.Length > 0 && indent.EndsWith(unit))
                opener = indent.Substring(0, indent.Length - unit.Length);

            if (opener != null && opener != indent)
            {
                indent = opener;
                offset = lineStart;
                head = indent + text.Substring(n);
            }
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

    // The title of the group of its templates in "Add New Item" ("C# Items"); languages that give the same title are one group.
    public virtual string ItemGroupTitle => Name;

    // The templates that the language offers for an item added here; none for a language that has no files.
    public virtual List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        return new List<ItemTemplate>();
    }

    ////////// ////////// ////////// ////////// //////////
    // Code beside the file of another language (Form1.form.cs, Form1.form.res.vb)

    // What the code beside a file of this language is a part of: the classes of the file (Form1.form.res: Form1 and its Resources) and their namespace. null for a language whose files
    // have no code beside them.
    public virtual CompanionRequest? DescribeCompanion(string path) => null;

    // Whether the language can write the code that goes beside a file of the language `kind` ("form", "res"): the part of the class that the file makes. It is a plain answer (no
    // text is made): the IDE asks it of each language to know what to offer.
    public virtual bool SupportsCompanion(string kind) => false;

    // The extension of the code file that is put beside the file (Form1.form + ".cs").
    public virtual string CompanionExtension => Extensions.Length > 0 ? Extensions[0] : "";

    // The code that goes beside the file; null when the language cannot write one for the kind (SupportsCompanion tells that without making it).
    public virtual CompanionCode? CreateCompanion(CompanionRequest request) => null;

    // The text of the code of a form with the method of an event handler added (the same text when it has it); the language writes the method its way.
    public virtual string AddEventHandler(string code, string handler) => code;

    ////////// ////////// ////////// ////////// //////////
    // New projects

    // What the project file calls the language when it is a main language of the sources ("csharp", "vb"); "" for a language that is not one: it is not offered by the wizard.
    public virtual string ProjectKey => "";

    // The title and the description of the language in the list of the wizard.
    public virtual string ProjectTitle => Name;
    public virtual string ProjectDescription => "";

    // The names of the types of the projects (ProjectKinds) that the language can finish: only a language that has the type of the template in its list is offered by the wizard.
    public virtual List<string> GetProjectKinds()
    {
        return new List<string>();
    }

    // The last step of a new project: the language adds the files that the type needs (the first source, Program.cs or Program.vb) to the project. The first file is the one that is opened.
    public virtual void FinishProject(ProjectFinish project)
    {
    }

    // The assemblies that the files of a template need: the shell adds them to the imports of the project when it has not them (System.Forms for a form).
    public virtual List<string> GetItemImports(string templateId)
    {
        return new List<string>();
    }

    // The files that a template makes (nothing is written to the disk); none when the template is not known.
    public virtual List<ItemFile> CreateItem(ItemRequest request)
    {
        return new List<ItemFile>();
    }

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

    ////////// ////////// ////////// ////////// //////////
    // How the language shows what it has: the prototypes of the members and of the types, its keywords, and the calls (the help of the params that is shown while the
    // arguments are written). The base is the way C# writes; a language that writes it another way overrides the parts.

    public string SignatureOpen = "(";          // the sign that opens the args of a call
    public string SignatureSeparator = ",";     // the sign between the args
    public string SignatureClose = ")";         // the sign that ends them

    // The name of a type of the compiler (Int32) as this language writes it.
    protected virtual string TypeText(string type)
    {
        return type;
    }

    // Replaces the words of a text that the map has (the names of the types: Int32 -> int).
    protected static string MapWords(string text, Dictionary<string, string> map)
    {
        string result = "";
        int i = 0;
        while (i < text.Length)
        {
            if (char.IsLetter(text[i]) || text[i] == '_')
            {
                int j = i;
                while (j < text.Length && (char.IsLetterOrDigit(text[j]) || text[j] == '_'))
                    j++;

                string word = text.Substring(i, j - i);
                string mapped;
                result += map.TryGetValue(word, out mapped) ? mapped : word;
                i = j;
            }
            else
            {
                result += text[i];
                i++;
            }
        }

        return result;
    }

    // A param as the language writes it: `ref int value`.
    protected virtual string ParameterText(string[] p)
    {
        string mode = p[2] == "ref" ? "ref " : (p[2] == "out" ? "out " : (p[2] == "params" ? "params " : ""));
        return mode + TypeText(p[1]) + " " + p[0];
    }

    // What comes before the params of a method (`static void Write`) and after them.
    protected virtual string MethodHead(SymbolInfo s)
    {
        return (s.IsStatic ? "static " : "") + (s.Type.Length > 0 ? TypeText(s.Type) + " " : "") + s.Name;
    }

    protected virtual string MethodTail(SymbolInfo s)
    {
        return "";
    }

    // A field, a property or an event: `int Size`.
    protected virtual string ValueText(SymbolInfo s)
    {
        return (s.IsStatic ? "static " : "") + (s.Type.Length > 0 ? TypeText(s.Type) + " " : "") + s.Name;
    }

    // The word that tells the kind of a type (class, struct ...).
    protected virtual string TypeKindWord(char kind)
    {
        return kind == 's' ? "struct" : (kind == 'i' ? "interface" : (kind == 'e' ? "enum" : "class"));
    }

    // The one-line text of a thing. For a method, `active` is the param that the call is at (-1: none), and its place in the text is told.
    public virtual string DescribeSymbol(SymbolInfo s, int active, out int highlightStart, out int highlightLength)
    {
        highlightStart = -1;
        highlightLength = 0;

        if (s.Kind == "method")
        {
            string text = MethodHead(s) + SignatureOpen;
            int count = s.Parameters.Count;
            if (active >= count && count > 0 && s.Parameters[count - 1][2] == "params")
                active = count - 1;

            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                    text += SignatureSeparator + " ";

                string p = ParameterText(s.Parameters[i]);
                if (i == active)
                {
                    highlightStart = text.Length;
                    highlightLength = p.Length;
                }

                text += p;
            }

            return text + SignatureClose + MethodTail(s);
        }

        if (s.Kind == "type")
        {
            string generic = s.Generics > 0 ? Describe(LanguageFact.GenericMark, s.Generics.ToString()) : "";
            return TypeKindWord(s.TypeKind) + " " + (s.Namespace.Length > 0 ? s.Namespace + "." : "") + s.Name + generic;
        }

        return ValueText(s);
    }

    // What is said of a keyword: the first line is the word as the language shows it, the other lines tell whose it is (`titles`: the names of the languages that have it).
    public virtual string DescribeKeyword(string word, string[] titles)
    {
        return "keyword " + word + "\n" + (titles.Length == 1 ? "A keyword of " + titles[0] + "." : "A keyword of the languages " + string.Join(", ", titles) + ".");
    }

    // Where a call is being written at the caret: the name before the `(` of the call that has the caret inside its args, and the index of the arg. False when the
    // caret is not in the args of a call (in a string or a comment, in a group, after a keyword like `if`). The words that are not calls are the language's keywords.
    public virtual bool FindCall(string text, int caret, out int nameStart, out int nameEnd, out int argIndex)
    {
        nameStart = 0;
        nameEnd = 0;
        argIndex = 0;

        // The groups that are open: the place of the sign (-1: it is not a call) and the count of the separators.
        List<int> opens = new List<int>();
        List<int> commas = new List<int>();
        List<int> names = new List<int>();
        int i = 0;
        while (i < caret)
        {
            int skipped = SkipLiteral(text, i, caret);
            if (skipped < 0)
                return false;           // the caret is in a string or a comment

            if (skipped > i)
            {
                i = skipped;
                continue;
            }

            if (Matches(text, i, SignatureOpen) && SignatureOpen.Length > 0)
            {
                int end = i;
                while (end > 0 && text[end - 1] == ' ')
                    end--;

                int start = end;
                while (start > 0 && IsIdentifierPart(text[start - 1]))
                    start--;

                bool call = start < end && !IsKeyword(text.Substring(start, end - start)) && IsIdentifierStart(text[start]);
                opens.Add(i);
                commas.Add(0);
                names.Add(call ? start : -1);
                i += SignatureOpen.Length;
                continue;
            }

            char c = text[i];
            if (c == '[' || c == '{')
            {
                opens.Add(i);
                commas.Add(0);
                names.Add(-1);
            }
            else if ((SignatureClose.Length > 0 && Matches(text, i, SignatureClose)) || c == ']' || c == '}')
            {
                if (opens.Count > 0)
                {
                    opens.RemoveAt(opens.Count - 1);
                    commas.RemoveAt(commas.Count - 1);
                    names.RemoveAt(names.Count - 1);
                }
            }
            else if (Matches(text, i, SignatureSeparator) && SignatureSeparator.Length > 0 && commas.Count > 0)
            {
                commas[commas.Count - 1] = commas[commas.Count - 1] + 1;
            }

            i++;
        }

        if (opens.Count == 0 || names[names.Count - 1] < 0)
            return false;

        int open = opens[opens.Count - 1];
        nameStart = names[names.Count - 1];
        nameEnd = open;
        while (nameEnd > nameStart && text[nameEnd - 1] == ' ')
            nameEnd--;

        argIndex = commas[commas.Count - 1];
        return true;
    }

    // The end of the comment or the string that starts at `i` (`i` when none starts there; -1 when it does not end before `limit`: the caret is in it).
    private int SkipLiteral(string text, int i, int limit)
    {
        for (int k = 0; k < LineComments.Length; k++)
        {
            string c = LineComments[k];
            if (c.Length > 0 && StartsAt(text, i, c) && (!char.IsLetter(c[0]) || i == 0 || !IsIdentifierPart(text[i - 1])))
            {
                int end = text.IndexOf('\n', i);
                return end < 0 || end >= limit ? -1 : end;
            }
        }

        if (BlockCommentOpen.Length > 0 && Matches(text, i, BlockCommentOpen))
        {
            int end = text.IndexOf(BlockCommentClose, i + BlockCommentOpen.Length);
            return end < 0 || end + BlockCommentClose.Length > limit ? -1 : end + BlockCommentClose.Length;
        }

        for (int k = 0; k < Strings.Count; k++)
        {
            StringRule rule = Strings[k];
            if (!Matches(text, i, rule.Open))
                continue;

            int p = i + rule.Open.Length;
            while (p < text.Length)
            {
                if (rule.Escape != '\0' && text[p] == rule.Escape)
                {
                    p += 2;
                    continue;
                }

                if (Matches(text, p, rule.Close))
                {
                    // A doubled quote is a quote inside the string (when the language has no escape char).
                    if (rule.Escape == '\0' && rule.Close.Length == 1 && rule.Open.EndsWith(rule.Close) && p + 1 < text.Length && text[p + 1] == rule.Close[0])
                    {
                        p += 2;
                        continue;
                    }

                    return p + rule.Close.Length > limit ? -1 : p + rule.Close.Length;
                }

                if (text[p] == '\n' && !rule.Multiline)
                    break;

                p++;
            }

            return p < limit ? p : -1;
        }

        return i;
    }

    private static bool Matches(string text, int i, string word)
    {
        return i + word.Length <= text.Length && text.Substring(i, word.Length) == word;
    }

    private bool StartsAt(string text, int i, string word)
    {
        if (i + word.Length > text.Length)
            return false;

        string part = text.Substring(i, word.Length);
        return CaseInsensitive ? part.ToLower() == word.ToLower() : part == word;
    }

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
