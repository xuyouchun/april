/*
 *  April.DevTools.Languages.dll
 *
 *  Completion: the words that can end the word before the caret. It is lexical: the keywords and the type names of the language, and the identifiers that the text has
 *  (nothing is known of what they mean).
 */

using System;
using System.Collections;

public enum CompletionKind : int
{
    Keyword = 0,
    TypeName,
    Word,           // an identifier of the text
    Member,         // a member that the compiler told
    Namespace,      // a part of a full name that goes on after a point
}

public class CompletionItem
{
    public string Text;
    public CompletionKind Kind;
    public string? Insert;                  // what is written in place of the word when it is taken (null: Text)
    public int CaretOffset = -1;            // where the caret goes in what is written (-1: after it)
    public bool Continues;                  // the list opens again after it is taken (a part of a name that goes on)
    public string? UsingNamespace;          // a type of a namespace that the file does not use: it is written with its using when the type is taken
    public object? Detail;                  // what is shown beside the list while the item is chosen (the editor knows its kind: MemberDetail)

    public CompletionItem(string text, CompletionKind kind)
    {
        Text = text;
        Kind = kind;
    }
}

public class CompletionResult
{
    public int Start;                       // where the word that is completed starts
    public int Length;                      // its length (what is before the caret)
    public List<CompletionItem> Items = new List<CompletionItem>();
}

public static class CompletionProvider
{
    // The most that Complete gives.
    public const int MaxItems = 200;

    // The start of the word that ends at `caret`.
    public static int WordStart(LanguageSupport language, string text, int caret)
    {
        int start = caret;
        while (start > 0 && language.IsIdentifierPart(text[start - 1]))
            start--;

        // A word does not start with a digit: that is a number.
        if (start < caret && char.IsDigit(text[start]))
            return caret;

        return start;
    }

    // The completions for the word before `caret` in `text` (an empty prefix gives everything), ordered: the ones that start with the prefix in the same case first, then
    // keywords, types, words, and by name.
    public static CompletionResult Complete(LanguageSupport language, string text, int caret)
    {
        CompletionResult result = new CompletionResult();
        int start = WordStart(language, text, Math.Max(0, Math.Min(caret, text.Length)));
        caret = Math.Max(0, Math.Min(caret, text.Length));
        string prefix = text.Substring(start, caret - start);
        string lowerPrefix = prefix.ToLower();

        result.Start = start;
        result.Length = caret - start;

        if (prefix.Length == 0 && !(caret > 0 && text[caret - 1] != ' '))
        {
            // After a space the list is of everything; it is the call of the user (Ctrl+Space), so it is given.
        }

        HashSet<string> seen = new HashSet<string>();
        List<CompletionItem> items = new List<CompletionItem>();

        foreach (string k in language.Keywords)
            Add(items, seen, language.WordText(k), CompletionKind.Keyword, prefix, lowerPrefix);

        foreach (string t in language.TypeNames)
            Add(items, seen, language.WordText(t), CompletionKind.TypeName, prefix, lowerPrefix);

        // The words of the text, except the one that is being typed (a language whose names are new ones does not offer them).
        List<Token> tokens = new List<Token>();
        int state = Lexer.StateNormal;
        int offset = 0;
        while (language.OffersWords && offset <= text.Length)
        {
            int end = text.IndexOf('\n', offset);
            if (end < 0)
                end = text.Length;

            string line = text.Substring(offset, end - offset);
            tokens.Clear();
            state = Lexer.TokenizeLine(language, line, state, tokens);

            for (int i = 0; i < tokens.Count; i++)
            {
                Token tok = tokens[i];
                if (tok.Kind != TokenKind.Identifier)
                    continue;

                // The word under the caret is not offered to itself.
                if (offset + tok.Start == start && offset + tok.End == caret)
                    continue;

                Add(items, seen, line.Substring(tok.Start, tok.Length), CompletionKind.Word, prefix, lowerPrefix);
            }

            offset = end + 1;
        }

        // The word that is typed is kept in the list, unless it is all that there is.
        if (items.Count == 1 && items[0].Text == prefix)
            items.Clear();

        items.Sort((a, b) => Compare(a, b, prefix));

        for (int i = 0; i < items.Count && i < MaxItems; i++)
            result.Items.Add(items[i]);

        return result;
    }

    private static void Add(List<CompletionItem> items, HashSet<string> seen, string word, CompletionKind kind, string prefix, string lowerPrefix)
    {
        if (word.Length < prefix.Length || word.Substring(0, prefix.Length).ToLower() != lowerPrefix)
            return;

        if (seen.Add(word))
            items.Add(new CompletionItem(word, kind));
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
