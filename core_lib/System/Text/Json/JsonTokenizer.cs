/*
 *  System.dll
 *
 *  JsonTokenizer: the tokens of a JSON text (RFC 8259), one after the other. The reader, the document and the nodes use it.
 */

namespace Text.Json;

using Collections;

////////// ////////// ////////// ////////// //////////

internal class JsonTokenizer
{
    public JsonTokenizer(String text, JsonReaderOptions? options)
    {
        __s = text;
        __len = text.Length;
        __options = options == null ? new JsonReaderOptions() : options.Clone();
        __maxDepth = __options.Depth;
        __stack = new List<Boolean>();

        // The byte order mark of a text that was decoded is not a character of the JSON.
        if (__len > 0 && __s[0] == '﻿')
            __pos = 1;
    }

    // ---- The states

    // What the tokenizer waits for.
    private static Int32 StTop => 0;            // The value of the document.
    private static Int32 StEnd => 1;            // The end of the text, the document has its value.
    private static Int32 StArrayFirst => 2;     // After [ : a value or ].
    private static Int32 StArrayNext => 3;      // After a value of an array: , or ].
    private static Int32 StArrayValue => 4;     // After a comma of an array: a value (or ] when the comma may be the last).
    private static Int32 StObjectFirst => 5;    // After { : a name or }.
    private static Int32 StObjectNext => 6;     // After a value of an object: , or }.
    private static Int32 StObjectName => 7;     // After a comma of an object: a name (or } when the comma may be the last).
    private static Int32 StObjectValue => 8;    // After a name and its colon: a value.
    private static Int32 StObjectColon => 9;    // After a name: the colon (the comments may be before it).

    // ---- The current token

    public JsonTokenType Type;

    // The characters of the token: a string and a name have their quotation marks (the value is Start + 1 to End - 1).
    public Int32 Start;
    public Int32 End;
    public Boolean HasEscapes;

    // The depth of the token: the one of the container that has it (the start and the end of an object have the same).
    public Int32 Depth;

    public Int32 Position => __pos;

    public String Text => __s;

    public JsonReaderOptions Options => __options;

    // The text of a token that is a comment, a number or a literal; the string of a string or a name (the escapes are decoded).
    public String Value
    {
        get
        {
            switch (Type)
            {
                case JsonTokenType.String:
                case JsonTokenType.PropertyName:
                    return Unescape(Start + 1, End - 1, HasEscapes);

                case JsonTokenType.Comment:
                    return __s.Substring(Start, End - Start);

                default:
                    return __s.Substring(Start, End - Start);
            }
        }
    }

    // ---- Reading

    // The next token: false at the end of the text (an error when the document is not complete).
    public Boolean Read()
    {
        while (true)
        {
            __SkipSpaces();

            if (__pos >= __len)
            {
                if (__state != StEnd || __stack.Count > 0)
                    throw MakeError(__stack.Count > 0 ? "Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed." : "The input does not contain any JSON tokens. Expected the document to contain a single JSON value.", __pos);

                Type = JsonTokenType.None;
                return false;
            }

            Char c = __s[__pos];

            if (c == '/')
            {
                if (__options.CommentHandling == JsonCommentHandling.Disallow)
                    throw MakeError("'/' is invalid start of a value.", __pos);

                __ReadComment();

                if (__options.CommentHandling == JsonCommentHandling.Skip)
                    continue;

                return true;
            }

            // The comma or the colon that is between the tokens is not a token.
            if (__ReadSeparator(c))
                continue;

            __ReadToken(c);
            return true;
        }

        return false;
    }

    // A comma after a value: the next token is a value or a name. Returns true when the character was a comma.
    private Boolean __ReadSeparator(Char c)
    {
        if (c == ':' && __state == StObjectColon)
        {
            __state = StObjectValue;
            __pos++;
            return true;
        }

        if (c != ',')
            return false;

        if (__state == StArrayNext)
        {
            __state = StArrayValue;
        }
        else if (__state == StObjectNext)
        {
            __state = StObjectName;
        }
        else
        {
            throw MakeError("'" + c + "' is invalid " + __Where() + ".", __pos);
        }

        __pos++;
        return true;
    }

    private String __Where()
    {
        if (__state == StEnd)
            return "after a single JSON value. Expected end of data";

        if (__state == StTop)
            return "start of a value";

        if (__state == StObjectFirst || __state == StObjectName)
            return "start of a property name or value. Expected a '\"' or '}'";

        if (__state == StObjectValue || __state == StArrayFirst || __state == StArrayValue)
            return "start of a value";

        if (__state == StObjectColon)
            return "after a property name. Expected a ':'";

        return "after a value";
    }

    private Void __ReadToken(Char c)
    {
        Boolean afterValue = __state == StArrayNext || __state == StObjectNext;

        if (__state == StEnd)
            throw MakeError("'" + c + "' is invalid after a single JSON value. Expected end of data.", __pos);

        // The end of a container.
        if (c == ']' || c == '}')
        {
            __ReadEnd(c, afterValue);
            return;
        }

        if (afterValue)
            throw MakeError("'" + c + "' is invalid after a value. Expected either ',', '}', or ']'.", __pos);

        // The colon is not a token (it was taken by the separators): another character after a name is an error.
        if (__state == StObjectColon)
            throw MakeError("'" + c + "' is invalid after a property name. Expected a ':'.", __pos);

        // A name.
        if (__state == StObjectFirst || __state == StObjectName)
        {
            if (c != '"')
                throw MakeError("'" + c + "' is an invalid start of a property name. Expected a '\"'.", __pos);

            __ReadString(JsonTokenType.PropertyName);
            __state = StObjectColon;
            return;
        }

        __ReadValue(c);
    }

    private Void __ReadEnd(Char c, Boolean afterValue)
    {
        Boolean array = c == ']';
        Boolean ok;

        if (__stack.Count == 0 || __stack[__stack.Count - 1] != !array)
            ok = false;
        else if (array)
            ok = __state == StArrayFirst || __state == StArrayNext || (__state == StArrayValue && __options.AllowTrailingCommas);
        else
            ok = __state == StObjectFirst || __state == StObjectNext || (__state == StObjectName && __options.AllowTrailingCommas);

        if (!ok)
        {
            if (__stack.Count == 0)
                throw MakeError("'" + c + "' is an invalid start of a value.", __pos);

            if (__stack[__stack.Count - 1] == array)
                throw MakeError("The JSON " + (array ? "array" : "object") + " is ended by '" + c + "', but a '" + (array ? "}" : "]") + "' was expected.", __pos);

            if (__state == StObjectValue)
                throw MakeError("'" + c + "' is an invalid start of a value.", __pos);

            throw MakeError("'" + c + "' is invalid " + __Where() + ".", __pos);
        }

        Start = __pos;
        __pos++;
        End = __pos;
        HasEscapes = false;
        __stack.RemoveAt(__stack.Count - 1);
        Depth = __stack.Count;
        Type = array ? JsonTokenType.EndArray : JsonTokenType.EndObject;
        __AfterValue();
    }

    // The state after a value: the one of the container that has it.
    private Void __AfterValue()
    {
        if (__stack.Count == 0)
            __state = StEnd;
        else
            __state = __stack[__stack.Count - 1] ? StObjectNext : StArrayNext;
    }

    private Void __ReadValue(Char c)
    {
        Start = __pos;
        HasEscapes = false;
        Depth = __stack.Count;

        switch (c)
        {
            case '{':
            case '[':
                if (__stack.Count >= __maxDepth)
                    throw MakeError("The maximum configured depth of " + __maxDepth + " has been exceeded. Cannot read next JSON " + (c == '{' ? "object" : "array") + ".", __pos);

                __pos++;
                End = __pos;
                __stack.Add(c == '{');
                __state = c == '{' ? StObjectFirst : StArrayFirst;
                Type = c == '{' ? JsonTokenType.StartObject : JsonTokenType.StartArray;
                return;

            case '"':
                __ReadString(JsonTokenType.String);
                break;

            case 't':
                __ReadLiteral("true", JsonTokenType.True);
                break;

            case 'f':
                __ReadLiteral("false", JsonTokenType.False);
                break;

            case 'n':
                __ReadLiteral("null", JsonTokenType.Null);
                break;

            default:
                if (c == '-' || (c >= '0' && c <= '9'))
                    __ReadNumber();
                else
                    throw MakeError("'" + c + "' is an invalid start of a value.", __pos);

                break;
        }

        __AfterValue();
    }

    // ---- The tokens

    private Void __ReadString(JsonTokenType type)
    {
        Start = __pos;
        HasEscapes = false;
        Depth = __stack.Count;
        Int32 p = __pos + 1;

        while (true)
        {
            if (p >= __len)
                throw MakeError("The JSON string is not closed: the JSON data ended.", __len);

            Char c = __s[p];

            if (c == '"')
                break;

            if (c < ' ')
                throw MakeError("Invalid character within a JSON string: control characters must be escaped.", p);

            if (c == '\\')
            {
                HasEscapes = true;
                p = __CheckEscape(p);
                continue;
            }

            p++;
        }

        __pos = p + 1;
        End = __pos;
        Type = type;
    }

    // The escape that starts at the backslash: its end.
    private Int32 __CheckEscape(Int32 p)
    {
        if (p + 1 >= __len)
            throw MakeError("The JSON string is not closed: the JSON data ended.", __len);

        Char e = __s[p + 1];

        switch (e)
        {
            case '"':
            case '\\':
            case '/':
            case 'b':
            case 'f':
            case 'n':
            case 'r':
            case 't':
                return p + 2;

            case 'u':
                for (Int32 k = 0; k < 4; k++)
                {
                    if (p + 2 + k >= __len || !__IsHex(__s[p + 2 + k]))
                        throw MakeError("'" + (p + 2 + k < __len ? __s[p + 2 + k].ToString() : "") + "' is not a hexadecimal digit of a \\u escape.", p + 2 + k);
                }

                return p + 6;

            default:
                throw MakeError("'" + e + "' is an invalid escapment within a JSON string. The string should be correctly escaped.", p + 1);
        }
    }

    private static Boolean __IsHex(Char c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

    private Void __ReadLiteral(String word, JsonTokenType type)
    {
        for (Int32 k = 0; k < word.Length; k++)
        {
            if (__pos + k >= __len || __s[__pos + k] != word[k])
                throw MakeError("'" + (__pos + k < __len ? __s[__pos + k].ToString() : "") + "' is an invalid literal: expected '" + word + "'.", __pos + k);
        }

        __pos += word.Length;
        __RequireDelimiter();
        End = __pos;
        Type = type;
    }

    private Void __ReadNumber()
    {
        Int32 p = __pos;

        if (__s[p] == '-')
            p++;

        if (p >= __len)
            throw MakeError("Expected a digit after '-': the JSON data ended.", p);

        if (__s[p] == '0')
        {
            p++;
        }
        else if (__s[p] >= '1' && __s[p] <= '9')
        {
            while (p < __len && __s[p] >= '0' && __s[p] <= '9')
                p++;
        }
        else
        {
            throw MakeError("'" + __s[p] + "' is an invalid number: a digit is expected.", p);
        }

        if (p < __len && __s[p] == '.')
        {
            p++;

            if (p >= __len || __s[p] < '0' || __s[p] > '9')
                throw MakeError("'" + (p < __len ? __s[p].ToString() : "") + "' is an invalid number: a digit is expected after '.'.", p);

            while (p < __len && __s[p] >= '0' && __s[p] <= '9')
                p++;
        }

        if (p < __len && (__s[p] == 'e' || __s[p] == 'E'))
        {
            p++;

            if (p < __len && (__s[p] == '+' || __s[p] == '-'))
                p++;

            if (p >= __len || __s[p] < '0' || __s[p] > '9')
                throw MakeError("'" + (p < __len ? __s[p].ToString() : "") + "' is an invalid number: a digit is expected in the exponent.", p);

            while (p < __len && __s[p] >= '0' && __s[p] <= '9')
                p++;
        }

        __pos = p;
        __RequireDelimiter();
        End = __pos;
        Type = JsonTokenType.Number;
    }

    // A number or a literal ends at a space, a comma, a bracket, a brace, the start of a comment or the end of the text.
    private Void __RequireDelimiter()
    {
        if (__pos >= __len)
            return;

        Char c = __s[__pos];

        if (c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == ',' || c == ']' || c == '}' || c == '/')
            return;

        throw MakeError("'" + c + "' is invalid after a value. Expected either ',', '}', or ']'.", __pos);
    }

    private Void __ReadComment()
    {
        Start = __pos;
        HasEscapes = false;
        Depth = __stack.Count;

        if (__pos + 1 >= __len)
            throw MakeError("Unexpected end of data while reading a comment.", __len);

        Char kind = __s[__pos + 1];

        if (kind == '/')
        {
            Int32 end = __pos + 2;

            while (end < __len && __s[end] != '\n' && __s[end] != '\r')
                end++;

            Start = __pos + 2;
            End = end;
            __pos = end;
        }
        else if (kind == '*')
        {
            Int32 close = __s.IndexOf("*/", __pos + 2);

            if (close < 0)
                throw MakeError("Expected end of comment, but instead reached end of data.", __len);

            Start = __pos + 2;
            End = close;
            __pos = close + 2;
        }
        else
        {
            throw MakeError("'" + kind + "' is invalid after '/' at the start of a comment.", __pos + 1);
        }

        Type = JsonTokenType.Comment;
    }

    private Void __SkipSpaces()
    {
        while (__pos < __len)
        {
            Char c = __s[__pos];

            if (c != ' ' && c != '\t' && c != '\n' && c != '\r')
                break;

            __pos++;
        }
    }

    // ---- The text of a string

    // The characters from start to end, the escapes decoded.
    public String Unescape(Int32 start, Int32 end, Boolean escaped)
    {
        if (!escaped)
            return __s.Substring(start, end - start);

        StringBuilder sb = new StringBuilder();
        Int32 p = start;

        while (p < end)
        {
            Char c = __s[p];

            if (c != '\\')
            {
                sb.Append(c);
                p++;
                continue;
            }

            Char e = __s[p + 1];

            switch (e)
            {
                case 'b':
                    sb.Append('\b');
                    break;

                case 'f':
                    sb.Append('\f');
                    break;

                case 'n':
                    sb.Append('\n');
                    break;

                case 'r':
                    sb.Append('\r');
                    break;

                case 't':
                    sb.Append('\t');
                    break;

                case 'u':
                    sb.Append((Char)__Hex4(p + 2));
                    p += 4;
                    break;

                default:
                    sb.Append(e);
                    break;
            }

            p += 2;
        }

        return sb.ToString();
    }

    private Int32 __Hex4(Int32 at)
    {
        Int32 value = 0;

        for (Int32 k = 0; k < 4; k++)
        {
            Char c = __s[at + k];
            Int32 d = c >= '0' && c <= '9' ? c - '0' : (c >= 'a' && c <= 'f' ? c - 'a' + 10 : c - 'A' + 10);
            value = value * 16 + d;
        }

        return value;
    }

    // ---- Errors

    // The line (from 0) and the position in it, in bytes of the UTF-8 (from 0), of a character.
    public Void Locate(Int32 pos, out Int64 line, out Int64 column)
    {
        line = 0;
        Int32 lineStart = 0;
        Int32 limit = pos < __len ? pos : __len;

        for (Int32 k = 0; k < limit; k++)
        {
            if (__s[k] == '\n')
            {
                line++;
                lineStart = k + 1;
            }
        }

        column = 0;

        for (Int32 k = lineStart; k < limit; k++)
        {
            Int32 c = (Int32)__s[k];

            if (c < 0x80)
                column += 1;
            else if (c < 0x800)
                column += 2;
            else if (Char.IsSurrogate(__s[k]))
                column += 2;
            else
                column += 3;
        }
    }

    internal JsonException MakeError(String message, Int32 pos)
    {
        Int64 line = 0;
        Int64 column = 0;
        Locate(pos, out line, out column);
        return new JsonException(message + " LineNumber: " + line + " | BytePositionInLine: " + column + ".", null, line, column);
    }

    private String __s;
    private Int32 __len;
    private Int32 __pos;
    private JsonReaderOptions __options;
    private Int32 __maxDepth;

    // The containers that are open: true for an object, false for an array.
    private List<Boolean> __stack;
    private Int32 __state;
}
