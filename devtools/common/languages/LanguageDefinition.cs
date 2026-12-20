/*
 *  April.DevTools.Languages.dll
 *
 *  LanguageDefinition: what the lexer needs to know of a language: the words, the comments, the strings. Languages.cs has the ones of the IDE; a program can make more.
 */

import System;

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

public class LanguageDefinition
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

    public LanguageDefinition(string name)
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
}
