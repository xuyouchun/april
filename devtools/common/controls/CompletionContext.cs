/*
 *  April.DevTools.Controls.dll
 *
 *  CompletionContext: what the compiler says can be written at the place of the caret, and ContextCompletion: the list that is made of it.
 *
 *  The compiler is asked with the name __april_complete__ put at the place (a text that is not saved, given in memory). The languages that have the place tell what their
 *  grammar takes there (ExpectedSet: tokens, and the names of rules), a language of April can have added or taken away; after a point the compiler tells the members of the
 *  type (MemberList). The lists of all the languages that have the place are put together. What is a word of the lexical completion (CompletionProvider: the keywords and
 *  the type names of the language of the file, the words of the text) is the base: the grammar chooses among the keywords, and adds what the lexical lists do not have.
 */

using System;
using System.Collections;
using April.DevTools.Languages;
using April.DevTools.Processes;

public class CompletionContext
{
    public int Start;                                           // where the word that is completed starts
    public MemberList? Members;                                 // after a point: the members of the type
    public MemberList? Scope;                                   // in a body: what the code can name (the members of its type)
    public List<ExpectedSet> Expected = new List<ExpectedSet>();    // what the grammar of each language that has the place takes
    public FileTypes? Types;                                    // the types that the code of the file can name

    // Whether the compiler said something of the place.
    public bool Known => Members != null || Expected.Count > 0;
}

public static class ContextCompletion
{
    // The list for the word before the caret: the word starts at context.Start.
    public static CompletionResult Build(LanguageSupport language, string text, int caret, CompletionContext context)
    {
        CompletionResult lexical = CompletionProvider.Complete(language, text, caret);
        CompletionResult result = new CompletionResult();
        result.Start = lexical.Start;
        result.Length = lexical.Length;

        string prefix = text.Substring(lexical.Start, caret - lexical.Start);
        string lower = prefix.ToLower();

        // After a point only the members can follow.
        if (context.Members != null)
        {
            MemberDetail.AddItems(context.Members, lower, CompletionProvider.MaxItems, result.Items, language);
            return result;
        }

        // What the languages take: the words that are tokens, and the kinds of things.
        HashSet<string> tokens = new HashSet<string>();
        Dictionary<string, List<string>> owners = new Dictionary<string, List<string>>();     // the languages that have each token
        bool types = false, names2 = false;
        for (int s = 0; s < context.Expected.Count; s++)
        {
            ExpectedSet set = context.Expected[s];
            for (int i = 0; i < set.Items.Count; i++)
            {
                ExpectedItem item = set.Items[i];
                if (item.IsClass)
                {
                    // The words of the text can be written (a name, a constant), the text of the kind itself cannot.
                    names2 = true;
                }
                else if (item.IsRule)
                {
                    // The mark of the rule in the pattern says it; a rule that has none is read by its name.
                    if (item.As.Length > 0)
                    {
                        string[] kinds = item.As.Split(',');
                        for (int k = 0; k < kinds.Length; k++)
                        {
                            types = types || kinds[k] == "type";
                            names2 = names2 || kinds[k] == "name";
                        }
                    }
                    else
                    {
                        string rule = item.Text.ToLower();
                        types = types || rule.Contains("type");
                        names2 = names2 || rule.Contains("expr") || rule.Contains("name") || rule.Contains("ident") || rule.Contains("factor") || rule.Contains("term")
                                 || rule.Contains("primary") || rule.Contains("literal") || rule.Contains("arg");
                    }
                }
                else if (IsWord(item.Text))
                {
                    string key = language.CaseInsensitive ? item.Text.ToLower() : item.Text;
                    tokens.Add(key);
                    List<string>? who;
                    if (!owners.TryGetValue(key, out who))
                    {
                        who = new List<string>();
                        owners[key] = who;
                    }

                    if (!who.Contains(set.Lang))
                        who.Add(set.Lang);
                }
            }
        }

        bool restricted = context.Expected.Count > 0;
        bool inBody = restricted && InsideBody(text, lexical.Start);
        HashSet<string> seen = new HashSet<string>();
        List<CompletionItem> items = new List<CompletionItem>();

        // The types that the compiler says the code can name (the ones of the namespaces that the file uses first): the name is written, the generic params follow it.
        if (types && context.Types != null)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < context.Types.Items.Count; i++)
                {
                    TypeEntry entry = context.Types.Items[i];
                    bool used = entry.Namespace.Length == 0 || context.Types.Used.Contains(entry.Namespace);
                    if (used != (pass == 0) || !entry.Name.ToLower().StartsWith(lower) || !seen.Add(entry.Name + "`" + entry.Generics))
                        continue;

                    // A generic type is shown with its params open (`List<>`, `List(Of )` in Visual Basic); only the name is written when it is taken.
                    CompletionItem item = new CompletionItem(entry.Name + GenericMark(language, entry.Generics), CompletionKind.TypeName);
                    item.Insert = entry.Name;
                    item.Detail = MemberDetail.ForType(entry, language);
                    if (!used)
                        item.UsingNamespace = entry.Namespace;

                    items.Add(item);
                }
            }
        }

        // The members of the type that the code is in (the fields that the form language makes, the private ones) are names that can be written.
        if (context.Scope != null && (names2 || !restricted))
        {
            List<CompletionItem> own = new List<CompletionItem>();
            MemberDetail.AddItems(context.Scope, lower, CompletionProvider.MaxItems, own, language);
            for (int i = 0; i < own.Count; i++)
                if (seen.Add(own[i].Text))
                    items.Add(own[i]);
        }

        // The keywords: all the lexical ones when nothing is said, else the ones that the grammar takes. A token that the lexical list does not have is added (a word of
        // a language of April).
        for (int i = 0; i < lexical.Items.Count; i++)
        {
            CompletionItem item = lexical.Items[i];
            bool keep = true;
            if (restricted)
            {
                if (item.Kind == CompletionKind.Keyword)
                    keep = tokens.Contains(language.CaseInsensitive ? item.Text.ToLower() : item.Text) && !(inBody && MemberOnly.Contains(language.CaseInsensitive ? item.Text.ToLower() : item.Text));
                else if (item.Kind == CompletionKind.TypeName)
                    keep = types;
                else
                    keep = names2 || types;
            }

            if (keep && seen.Add(item.Text))
            {
                if (item.Kind == CompletionKind.Keyword)
                    item.Detail = KeywordDetail(language.CaseInsensitive ? item.Text.ToLower() : item.Text, owners, language);

                items.Add(item);
            }
        }

        foreach (string token in tokens)
        {
            if (token.ToLower().StartsWith(lower) && !(inBody && MemberOnly.Contains(token)) && seen.Add(language.WordText(token)))
            {
                CompletionItem word = new CompletionItem(language.WordText(token), CompletionKind.Keyword);
                word.Detail = KeywordDetail(token, owners, language);
                items.Add(word);
            }
        }

        // The word that is typed is kept in the list (`int` is still offered after it is typed, next to `internal`), unless it is all that there is.
        if (items.Count == 1 && items[0].Text == prefix)
            items.Clear();

        items.Sort((a, b) => Compare(a, b, prefix));
        for (int i = 0; i < items.Count && i < CompletionProvider.MaxItems; i++)
            result.Items.Add(items[i]);

        return result;
    }

    // What is shown for a keyword: the languages of the grammars that take it here (when the compiler said), else the language of the file.
    private static MemberDetail KeywordDetail(string word, Dictionary<string, List<string>> owners, LanguageSupport language)
    {
        List<string>? who;
        string[] ids = owners.TryGetValue(language.CaseInsensitive ? word.ToLower() : word, out who) && who.Count > 0 ? who.ToArray() : new string[] { language.Name };
        return MemberDetail.ForKeyword(word, ids, language);
    }

    // The open params of a generic type as the language writes them (`<,>`, `(Of ,)`): the language tells, "" when it has no generics.
    public static string GenericMark(LanguageSupport language, int count)
    {
        if (count <= 0)
            return "";

        return language.Describe(LanguageFact.GenericMark, count.ToString());
    }

    // The modifiers that only a member of a type has: the grammar of a local declaration shares them, but they are no help in the body of a method.
    private static readonly HashSet<string> MemberOnly = new HashSet<string>(new string[] {
        "abstract", "override", "virtual", "sealed", "extern", "public", "private", "protected", "internal", "partial", "volatile", "required" });

    // True when the place is in a block that a ")" (a method, a loop, an if) or a lambda arrow opens: braces are counted, text of strings and comments is skipped.
    public static bool InsideBody(string text, int position)
    {
        List<bool> blocks = new List<bool>();
        char last = ' ';
        for (int i = 0; i < position && i < text.Length; i++)
        {
            char c = text[i];
            if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < position && i < text.Length && text[i] != '\n')
                    i++;
                continue;
            }

            if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                int end = text.IndexOf("*/", i + 2);
                i = end < 0 ? text.Length : end + 1;
                continue;
            }

            if (c == '"' || c == '\'')
            {
                for (i++; i < position && i < text.Length && text[i] != c && text[i] != '\n'; i++)
                    if (text[i] == '\\')
                        i++;
                last = c;
                continue;
            }

            if (c == '{')
            {
                blocks.Add(last == ')');
            }
            else if (c == '}')
            {
                if (blocks.Count > 0)
                    blocks.RemoveAt(blocks.Count - 1);
            }

            if (!char.IsWhiteSpace(c))
                last = c;
        }

        return blocks.Contains(true);
    }

    // A token that is written with letters (a keyword), not a sign.
    public static bool IsWord(string text)
    {
        return text.Length > 0 && (char.IsLetter(text[0]) || text[0] == '_');
    }

    private static int Compare(CompletionItem a, CompletionItem b, string prefix)
    {
        bool aExact = a.Text.StartsWith(prefix), bExact = b.Text.StartsWith(prefix);
        if (aExact != bExact)
            return aExact ? -1 : 1;

        if (a.Kind != b.Kind)
            return (int)a.Kind - (int)b.Kind;

        int c = a.Text.ToLower().CompareTo(b.Text.ToLower());
        return c != 0 ? c : a.Text.CompareTo(b.Text);
    }
}
