/*
 *  April.DevTools.Settings.dll
 *
 *  ColorScheme: the colors of the editor (text, background, gutter, selection, the kinds of tokens), a light one and a dark one, as JSON ("#RRGGBB").
 */

using System;
using System.Collections;
using System.Drawing;
using System.Text.Json.Nodes;
using April.DevTools.Languages;

public class ColorScheme
{
    public string Name = "";
    public Color Background;
    public Color Foreground;
    public Color LineNumber;
    public Color LineNumberBackground;
    public Color CurrentLine;
    public Color Selection;
    public Color Caret;
    public Color[] Tokens = new Color[11];          // by TokenKind

    public Color ForToken(TokenKind kind)
    {
        int i = (int)kind;
        return i >= 0 && i < Tokens.Length ? Tokens[i] : Foreground;
    }

    // A word that is a keyword of a language that the file does not say yet: the color of the keywords, dimmer (toward the background).
    public Color PendingKeyword => ForToken(TokenKind.Keyword).Lerp(Background, 0.5f);

    public static ColorScheme Light()
    {
        ColorScheme s = new ColorScheme();
        s.Name = "light";
        s.Background = Color.FromArgb(255, 255, 255);
        s.Foreground = Color.FromArgb(30, 30, 30);
        s.LineNumber = Color.FromArgb(140, 140, 140);
        s.LineNumberBackground = Color.FromArgb(245, 245, 245);
        s.CurrentLine = Color.FromArgb(240, 245, 255);
        s.Selection = Color.FromArgb(173, 214, 255);
        s.Caret = Color.FromArgb(0, 0, 0);
        s.SetTokens(Color.FromArgb(30, 30, 30), Color.FromArgb(0, 0, 255), Color.FromArgb(43, 145, 175), Color.FromArgb(30, 30, 30), Color.FromArgb(9, 134, 88),
                    Color.FromArgb(163, 21, 21), Color.FromArgb(0, 128, 0), Color.FromArgb(60, 60, 60), Color.FromArgb(60, 60, 60), Color.FromArgb(128, 0, 128),
                    Color.FromArgb(150, 80, 0));
        return s;
    }

    public static ColorScheme Dark()
    {
        ColorScheme s = new ColorScheme();
        s.Name = "dark";
        s.Background = Color.FromArgb(30, 30, 30);
        s.Foreground = Color.FromArgb(212, 212, 212);
        s.LineNumber = Color.FromArgb(133, 133, 133);
        s.LineNumberBackground = Color.FromArgb(37, 37, 38);
        s.CurrentLine = Color.FromArgb(42, 45, 46);
        s.Selection = Color.FromArgb(38, 79, 120);
        s.Caret = Color.FromArgb(255, 255, 255);
        s.SetTokens(Color.FromArgb(212, 212, 212), Color.FromArgb(86, 156, 214), Color.FromArgb(78, 201, 176), Color.FromArgb(212, 212, 212), Color.FromArgb(181, 206, 168),
                    Color.FromArgb(206, 145, 120), Color.FromArgb(106, 153, 85), Color.FromArgb(212, 212, 212), Color.FromArgb(212, 212, 212), Color.FromArgb(197, 134, 192),
                    Color.FromArgb(220, 220, 170));
        return s;
    }

    // The scheme of the name ("light", "dark"); the light one for another name.
    public static ColorScheme ByName(string name) => name == "dark" ? Dark() : Light();

    // Text, Keyword, TypeName, Identifier, Number, String, Comment, Operator, Punctuation, Preprocessor, Name.
    private void SetTokens(Color text, Color keyword, Color type, Color ident, Color number, Color str, Color comment, Color op, Color punct, Color pre, Color name)
    {
        Tokens[0] = text; Tokens[1] = keyword; Tokens[2] = type; Tokens[3] = ident; Tokens[4] = number;
        Tokens[5] = str; Tokens[6] = comment; Tokens[7] = op; Tokens[8] = punct; Tokens[9] = pre; Tokens[10] = name;
    }

    // "#RRGGBB"
    public static string Format(Color c)
    {
        return "#" + Hex(c.R) + Hex(c.G) + Hex(c.B);
    }

    private static string Hex(int v)
    {
        string digits = "0123456789ABCDEF";
        return digits[(v >> 4) & 15].ToString() + digits[v & 15].ToString();
    }

    // "#RRGGBB" or "RRGGBB"; false when the text is no color.
    public static bool TryParse(string text, out Color color)
    {
        color = Color.Black;
        string t = text.StartsWith("#") ? text.Substring(1) : text;
        if (t.Length != 6)
            return false;

        int v = 0;
        for (int i = 0; i < 6; i++)
        {
            int d = "0123456789abcdef".IndexOf(char.ToLower(t[i]));
            if (d < 0)
                return false;

            v = v * 16 + d;
        }

        color = Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255);
        return true;
    }

    public JsonObject ToJson()
    {
        JsonObject o = new JsonObject();
        o.Add("name", JsonValue.Create(Name));
        o.Add("background", JsonValue.Create(Format(Background)));
        o.Add("foreground", JsonValue.Create(Format(Foreground)));
        o.Add("lineNumber", JsonValue.Create(Format(LineNumber)));
        o.Add("lineNumberBackground", JsonValue.Create(Format(LineNumberBackground)));
        o.Add("currentLine", JsonValue.Create(Format(CurrentLine)));
        o.Add("selection", JsonValue.Create(Format(Selection)));
        o.Add("caret", JsonValue.Create(Format(Caret)));

        JsonObject t = new JsonObject();
        for (int i = 0; i < Tokens.Length; i++)
            t.Add(TokenName(i), JsonValue.Create(Format(Tokens[i])));

        o.Add("tokens", t);
        return o;
    }

    // Reads the colors that the object has over this scheme (the others stay as they are). The number of the colors that were read.
    public int LoadJson(JsonObject o)
    {
        int n = 0;
        n += Read(o, "background", ref Background);
        n += Read(o, "foreground", ref Foreground);
        n += Read(o, "lineNumber", ref LineNumber);
        n += Read(o, "lineNumberBackground", ref LineNumberBackground);
        n += Read(o, "currentLine", ref CurrentLine);
        n += Read(o, "selection", ref Selection);
        n += Read(o, "caret", ref Caret);

        JsonNode? name = o["name"];
        if (name != null)
            Name = name.GetValue<string>();

        JsonNode? t = o["tokens"];
        if (t != null)
        {
            JsonObject to = t.AsObject();
            for (int i = 0; i < Tokens.Length; i++)
                n += Read(to, TokenName(i), ref Tokens[i]);
        }

        return n;
    }

    private static int Read(JsonObject o, string key, ref Color color)
    {
        JsonNode? v = o[key];
        if (v == null)
            return 0;

        Color c;
        if (!TryParse(v.GetValue<string>(), out c))
            return 0;

        color = c;
        return 1;
    }

    private static string TokenName(int kind)
    {
        switch (kind)
        {
            case 0: return "text";
            case 1: return "keyword";
            case 2: return "typeName";
            case 3: return "identifier";
            case 4: return "number";
            case 5: return "string";
            case 6: return "comment";
            case 7: return "operator";
            case 8: return "punctuation";
            case 9: return "preprocessor";
            default: return "declaredName";
        }
    }
}
