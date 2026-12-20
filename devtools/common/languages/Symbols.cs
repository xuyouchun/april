/*
 *  April.DevTools.Languages.dll
 *
 *  SymbolScanner: the declarations of a source (the namespaces, the types, the methods, the properties and the fields) found with the tokens of the lexer, without a parse:
 *  it knows the shape of the declarations of the C family (csharp, c), it does not know what the names mean. It is what "go to definition" and "find a symbol" use.
 */

import System;

using System;
using System.Collections;

public enum SymbolKind : int
{
    Namespace = 0,
    Class,
    Struct,
    Interface,
    Enum,
    Method,
    Constructor,
    Property,
    Field,
    EnumMember,
}

public class Symbol
{
    public string Name = "";
    public SymbolKind Kind;
    public int Line;                    // from 1
    public int Column;                  // from 1
    public string Container = "";       // the name of the type or the namespace that has it
    public string Path = "";

    public bool IsType => Kind == SymbolKind.Class || Kind == SymbolKind.Struct || Kind == SymbolKind.Interface || Kind == SymbolKind.Enum;
}

public static class SymbolScanner
{
    private class Tok
    {
        public TokenKind Kind;
        public string Text = "";
        public int Line;
        public int Column;
    }

    private static List<Tok> Flatten(LanguageDefinition language, string text)
    {
        List<Tok> toks = new List<Tok>();
        List<Token> line = new List<Token>();
        string[] lines = text.Replace("\r", "").Split('\n');
        int state = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            line.Clear();
            state = Lexer.TokenizeLine(language, lines[i], state, line);

            for (int k = 0; k < line.Count; k++)
            {
                Token t = line[k];
                if (t.Kind == TokenKind.Comment || t.Kind == TokenKind.String || t.Kind == TokenKind.Preprocessor || t.Kind == TokenKind.Number)
                    continue;

                string s = lines[i].Substring(t.Start, t.Length);
                if (t.Kind == TokenKind.Text && s.Trim().Length == 0)
                    continue;

                Tok tok = new Tok();
                tok.Kind = t.Kind;
                tok.Text = s;
                tok.Line = i + 1;
                tok.Column = t.Start + 1;
                toks.Add(tok);
            }
        }

        // = and > that touch are =>
        for (int i = toks.Count - 2; i >= 0; i--)
        {
            Tok a = toks[i], b = toks[i + 1];
            if (a.Text == "=" && b.Text == ">" && a.Line == b.Line && a.Column + 1 == b.Column)
            {
                a.Text = "=>";
                toks.RemoveAt(i + 1);
            }
        }

        return toks;
    }

    private static bool Is(Tok? t, string text) => t != null && t.Text == text && (t.Kind == TokenKind.Punctuation || t.Kind == TokenKind.Operator || t.Kind == TokenKind.Keyword);

    private static bool IsName(Tok? t) => t != null && (t.Kind == TokenKind.Identifier || t.Kind == TokenKind.TypeName);

    private static bool IsModifier(Tok t)
    {
        return t.Kind == TokenKind.Keyword && (t.Text == "public" || t.Text == "private" || t.Text == "protected" || t.Text == "internal" || t.Text == "static"
            || t.Text == "extern" || t.Text == "unsafe" || t.Text == "virtual" || t.Text == "override" || t.Text == "inline" || t.Text == "explicit" || t.Text == "implicit");
    }

    // The kind of declaration that a keyword starts, or -1.
    private static int TypeKeyword(Tok t)
    {
        if (t.Kind != TokenKind.Keyword)
            return -1;

        switch (t.Text)
        {
            case "class": return (int)SymbolKind.Class;
            case "record": return (int)SymbolKind.Class;
            case "struct": return (int)SymbolKind.Struct;
            case "interface": return (int)SymbolKind.Interface;
            case "enum": return (int)SymbolKind.Enum;
            case "namespace": return (int)SymbolKind.Namespace;
            default: return -1;
        }
    }

    private static void Add(List<Symbol> list, string name, SymbolKind kind, Tok at, string container)
    {
        Symbol s = new Symbol();
        s.Name = name;
        s.Kind = kind;
        s.Line = at.Line;
        s.Column = at.Column;
        s.Container = container;
        list.Add(s);
    }

    public static List<Symbol> Scan(LanguageDefinition language, string text)
    {
        List<Symbol> result = new List<Symbol>();
        List<Tok> toks = Flatten(language, text);

        // The blocks: 0 the body of a type or a namespace, 1 anything else (a body of a method, an accessor, an initializer), 2 the body of an enum.
        List<int> blocks = new List<int>();
        List<string> names = new List<string>();
        int pendingKind = -1;
        string pendingName = "";

        for (int i = 0; i < toks.Count; i++)
        {
            Tok t = toks[i];
            Tok? prev = i > 0 ? toks[i - 1] : null;
            Tok? next = i + 1 < toks.Count ? toks[i + 1] : null;

            if (Is(t, "{"))
            {
                blocks.Add(pendingKind == (int)SymbolKind.Enum ? 2 : (pendingKind >= 0 ? 0 : 1));
                names.Add(pendingKind >= 0 ? pendingName : "");
                pendingKind = -1;
                continue;
            }

            if (Is(t, "}"))
            {
                if (blocks.Count > 0)
                {
                    blocks.RemoveAt(blocks.Count - 1);
                    names.RemoveAt(names.Count - 1);
                }

                continue;
            }

            if (Is(t, ";"))
            {
                pendingKind = -1;
                continue;
            }

            int top = blocks.Count == 0 ? 0 : blocks[blocks.Count - 1];
            if (top == 1)
                continue;

            string container = blocks.Count == 0 ? "" : names[names.Count - 1];

            if (top == 2)
            {
                // the members of an enum: a name before , = or }
                if (t.Kind == TokenKind.Identifier && (Is(next, ",") || Is(next, "=") || Is(next, "}")) && (prev == null || Is(prev, "{") || Is(prev, ",")))
                    Add(result, t.Text, SymbolKind.EnumMember, t, container);

                continue;
            }

            int tk = TypeKeyword(t);
            if (tk >= 0)
            {
                if (!IsName(next))
                    continue;

                // namespace A.B.C: the name is the whole
                string name = next!.Text;
                int j = i + 2;
                while (tk == (int)SymbolKind.Namespace && j + 1 < toks.Count && toks[j].Text == "." && IsName(toks[j + 1]))
                {
                    name += "." + toks[j + 1].Text;
                    j += 2;
                }

                Add(result, name, (SymbolKind)tk, next, container);
                pendingKind = tk;
                pendingName = name;
                i = j - 1;
                continue;
            }

            if (t.Kind != TokenKind.Identifier || pendingKind >= 0)
                continue;

            bool typeBefore = prev != null && (IsName(prev) || Is(prev, ">") || Is(prev, "]") || Is(prev, "?") || Is(prev, "*"));

            if (Is(next, "("))
            {
                bool ctor = prev == null || IsModifier(prev) || Is(prev, "}") || Is(prev, ";") || Is(prev, "{") || Is(prev, "]");
                if (ctor && t.Text == container)
                    Add(result, t.Text, SymbolKind.Constructor, t, container);
                else if (typeBefore)
                    Add(result, t.Text, SymbolKind.Method, t, container);
                else
                    continue;

                // the parameters: to the ) that goes with the (
                int depth = 0;
                int k = i + 1;
                for (; k < toks.Count; k++)
                {
                    if (Is(toks[k], "(")) depth++;
                    else if (Is(toks[k], ")") && --depth == 0) break;
                }

                // a body that is an expression (=> value;) is skipped to its end
                if (k + 1 < toks.Count && Is(toks[k + 1], "=>"))
                {
                    int paren = 0;
                    for (k = k + 2; k < toks.Count; k++)
                    {
                        if (Is(toks[k], "(") || Is(toks[k], "{") || Is(toks[k], "[")) paren++;
                        else if (Is(toks[k], ")") || Is(toks[k], "}") || Is(toks[k], "]")) paren--;
                        else if (paren <= 0 && Is(toks[k], ";")) break;
                    }
                }

                i = k;
                continue;
            }

            if (typeBefore && (Is(next, ";") || Is(next, "=") || Is(next, ",") || Is(next, "{") || Is(next, "=>")))
                Add(result, t.Text, Is(next, "{") || Is(next, "=>") ? SymbolKind.Property : SymbolKind.Field, t, container);
        }

        return result;
    }
}
