/*
 *  April.DevTools.Languages.dll
 *
 *  Lexer: reads the tokens of a line of text. It works a line at a time, so that an editor can read again only the lines that changed: what goes from a line to the next
 *  (inside a block comment or a string of many lines) is the state that the call returns, and that the call of the next line gets.
 *
 *  The state is 0 (normal), 1 (inside a block comment), or 2 + the index of the rule of the string (inside a string of many lines).
 */

using System;
using System.Collections;

public static class Lexer
{
    public const int StateNormal = 0;
    public const int StateBlockComment = 1;

    // Reads `line` that starts in `state`; the tokens are added to `tokens` (they cover the whole line, the spaces are Text tokens); returns the state at the end of the line.
    // Whether the word at the start follows the word `using` (only blanks between).
    private static bool AfterUsing(string line, List<Token> tokens, int start)
    {
        int p = start;
        while (p > 0 && (line[p - 1] == ' ' || line[p - 1] == '\t'))
            p--;

        return p >= 5 && p < start && line.Substring(p - 5, 5) == "using" && (p == 5 || !char.IsLetterOrDigit(line[p - 6]) && line[p - 6] != '_');
    }

    public static int TokenizeLine(LanguageSupport language, string line, int state, List<Token> tokens)
    {
        int first = tokens.Count;
        int end = TokenizeWords(language, line, state, tokens);
        language.ClassifyLine(line, tokens, first);
        return end;
    }

    private static int TokenizeWords(LanguageSupport language, string line, int state, List<Token> tokens)
    {
        int pos = 0;
        int n = line.Length;

        // What goes on from the line before.
        if (state == StateBlockComment)
        {
            int end = IndexOf(language, line, language.BlockCommentClose, 0);
            if (end < 0)
            {
                if (n > 0)
                    tokens.Add(new Token(TokenKind.Comment, 0, n));

                return StateBlockComment;
            }

            pos = end + language.BlockCommentClose.Length;
            tokens.Add(new Token(TokenKind.Comment, 0, pos));
        }
        else if (state >= 2)
        {
            StringRule rule = language.Strings[state - 2];
            int end = ScanStringEnd(language, line, 0, rule);
            if (end < 0)
            {
                if (n > 0)
                    tokens.Add(new Token(TokenKind.String, 0, n));

                return state;
            }

            pos = end;
            tokens.Add(new Token(TokenKind.String, 0, pos));
        }

        // A directive: the whole line, if it starts with the prefix.
        if (language.PreprocessorPrefix != '\0')
        {
            int first = pos;
            while (first < n && (line[first] == ' ' || line[first] == '\t'))
                first++;

            if (first < n && line[first] == language.PreprocessorPrefix && pos == 0)
            {
                if (first > 0)
                    tokens.Add(new Token(TokenKind.Text, 0, first));

                tokens.Add(new Token(TokenKind.Preprocessor, first, n - first));
                return StateNormal;
            }
        }

        while (pos < n)
        {
            char c = line[pos];

            // Spaces.
            if (c == ' ' || c == '\t')
            {
                int start = pos;
                while (pos < n && (line[pos] == ' ' || line[pos] == '\t'))
                    pos++;

                tokens.Add(new Token(TokenKind.Text, start, pos - start));
                continue;
            }

            // Comments.
            if (StartsWith(language, line, pos, language.BlockCommentOpen))
            {
                int end = IndexOf(language, line, language.BlockCommentClose, pos + language.BlockCommentOpen.Length);
                if (end < 0)
                {
                    tokens.Add(new Token(TokenKind.Comment, pos, n - pos));
                    return StateBlockComment;
                }

                int stop = end + language.BlockCommentClose.Length;
                tokens.Add(new Token(TokenKind.Comment, pos, stop - pos));
                pos = stop;
                continue;
            }

            if (IsLineComment(language, line, pos))
            {
                tokens.Add(new Token(TokenKind.Comment, pos, n - pos));
                return StateNormal;
            }

            // Strings.
            int rule = MatchString(language, line, pos);
            if (rule >= 0)
            {
                StringRule r = language.Strings[rule];
                int end = ScanStringEnd(language, line, pos + r.Open.Length, r);
                if (end < 0)
                {
                    tokens.Add(new Token(TokenKind.String, pos, n - pos));
                    return r.Multiline ? 2 + rule : StateNormal;
                }

                tokens.Add(new Token(TokenKind.String, pos, end - pos));
                pos = end;
                continue;
            }

            // Words.
            if (language.IsIdentifierStart(c))
            {
                int start = pos;
                while (pos < n && language.IsIdentifierPart(line[pos]))
                    pos++;

                string word = line.Substring(start, pos - start);
                TokenKind kind = language.IsKeyword(word) ? TokenKind.Keyword : (language.IsTypeName(word) ? TokenKind.TypeName : TokenKind.Identifier);

                // `using language x;` of April: "language" is a word of the statement, not a name.
                if (kind == TokenKind.Identifier && word == "language" && language.IsKeyword("using") && AfterUsing(line, tokens, start))
                    kind = TokenKind.Keyword;

                tokens.Add(new Token(kind, start, pos - start));
                continue;
            }

            // Numbers: digits, and what follows them (0x1F, 1.5e3, 10L ...).
            if (char.IsDigit(c) || (c == '.' && pos + 1 < n && char.IsDigit(line[pos + 1]) && (pos == 0 || line[pos - 1] != '.')))
            {
                int start = pos;
                pos++;
                while (pos < n && (char.IsLetterOrDigit(line[pos]) || line[pos] == '_' || line[pos] == '.'
                                   || ((line[pos] == '+' || line[pos] == '-') && (line[pos - 1] == 'e' || line[pos - 1] == 'E') && !IsHex(line, start))))
                {
                    // 1..5 and 1.Method(): the dot ends the number when a dot or a letter follows it.
                    if (line[pos] == '.' && (pos + 1 >= n || !char.IsDigit(line[pos + 1])))
                        break;

                    pos++;
                }

                tokens.Add(new Token(TokenKind.Number, start, pos - start));
                continue;
            }

            // The rest.
            if (language.PunctuationChars.IndexOf(c) >= 0)
                tokens.Add(new Token(TokenKind.Punctuation, pos, 1));
            else if (language.OperatorChars.IndexOf(c) >= 0)
                tokens.Add(new Token(TokenKind.Operator, pos, 1));
            else
                tokens.Add(new Token(TokenKind.Text, pos, 1));

            pos++;
        }

        return StateNormal;
    }

    private static bool IsHex(string line, int start)
    {
        return start + 1 < line.Length && line[start] == '0' && (line[start + 1] == 'x' || line[start + 1] == 'X');
    }

    private static bool StartsWith(LanguageSupport language, string line, int pos, string text)
    {
        if (text.Length == 0 || pos + text.Length > line.Length)
            return false;

        for (int i = 0; i < text.Length; i++)
        {
            char a = line[pos + i], b = text[i];
            if (a != b && !(language.CaseInsensitive && char.ToLower(a) == char.ToLower(b)))
                return false;
        }

        return true;
    }

    private static int IndexOf(LanguageSupport language, string line, string text, int begin)
    {
        if (text.Length == 0)
            return -1;

        for (int i = begin; i + text.Length <= line.Length; i++)
        {
            if (StartsWith(language, line, i, text))
                return i;
        }

        return -1;
    }

    private static bool IsLineComment(LanguageSupport language, string line, int pos)
    {
        for (int i = 0; i < language.LineComments.Length; i++)
        {
            string c = language.LineComments[i];
            if (!StartsWith(language, line, pos, c))
                continue;

            // A word that is a comment (Rem) must be a word of its own.
            if (language.IsIdentifierStart(c[0]))
            {
                bool before = pos == 0 || !language.IsIdentifierPart(line[pos - 1]);
                bool after = pos + c.Length >= line.Length || !language.IsIdentifierPart(line[pos + c.Length]);
                if (!before || !after)
                    continue;
            }

            return true;
        }

        return false;
    }

    // The index of the rule of a string that starts at pos, -1 if there is none (the longest opening wins).
    private static int MatchString(LanguageSupport language, string line, int pos)
    {
        int best = -1, bestLength = 0;
        for (int i = 0; i < language.Strings.Count; i++)
        {
            StringRule r = language.Strings[i];
            if (r.Open.Length > bestLength && StartsWith(language, line, pos, r.Open))
            {
                best = i;
                bestLength = r.Open.Length;
            }
        }

        return best;
    }

    // The index after the end of the string that goes on from `pos`; -1 if the line ends first.
    private static int ScanStringEnd(LanguageSupport language, string line, int pos, StringRule rule)
    {
        int i = pos;
        while (i < line.Length)
        {
            if (rule.Escape != '\0' && line[i] == rule.Escape)
            {
                i += 2;
                continue;
            }

            if (StartsWith(language, line, i, rule.Close))
            {
                // A doubled quote is a quote of the string ("" in VB and in @"..." of C#, '' in SQL), when the escape char is the quote.
                if (rule.Escape == '\0' && rule.Close.Length == 1 && i + 1 < line.Length && line[i + 1] == rule.Close[0] && rule.Multiline)
                {
                    i += 2;
                    continue;
                }

                return i + rule.Close.Length;
            }

            i++;
        }

        return -1;
    }
}
