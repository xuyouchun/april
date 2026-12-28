/*
 *  April.DevTools.Languages.dll
 *
 *  Token: a piece of a line of text that has a kind (the colors of the editor and the completion use it). A token is the range [Start, Start + Length) of the line.
 */

using System;

public enum TokenKind : int
{
    Text = 0,           // spaces and what is not told
    Keyword,
    TypeName,           // the names of the types that the language has (int, string ...)
    Identifier,
    Number,
    String,             // a string or a character, with the quotes
    Comment,
    Operator,
    Punctuation,
    Preprocessor,       // a line that starts with # (C, C#)
    Name,               // the name that a declaration gives (the `ok` of `Button ok (...)` in a .form file); a language says it with ClassifyLine
}

public struct Token
{
    public TokenKind Kind;
    public int Start;
    public int Length;

    public Token(TokenKind kind, int start, int length)
    {
        Kind = kind;
        Start = start;
        Length = length;
    }

    public int End => Start + Length;
}
