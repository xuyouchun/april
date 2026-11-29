// Utf8JsonReader: the tokens, the depth, the options (comments, trailing commas, the depth), the values of the tokens, Skip, the errors.

/* EXPECT

-- tokens
StartObject@0 PropertyName@1=a StartArray@1 Number@2=1 Number@2=2.5 Number@2=-3e2 True@2 False@2 Null@2 String@2=x EndArray@1 PropertyName@1=b StartObject@1 PropertyName@2=c StartObject@2 EndObject@2 PropertyName@2=d StartArray@2 EndArray@2 EndObject@1 EndObject@0 
StartArray@0 EndArray@0 
String@0=top 
Number@0=12 
Null@0 
StartArray@0 StartArray@1 StartArray@2 Number@3=1 EndArray@2 EndArray@1 EndArray@0 
StartObject@0 PropertyName@1=k String@1=aB|	"\/ EndObject@0 
True
-- numbers
StartArray@0 Number@1=0 Number@1=-0 Number@1=1e5 Number@1=1E+5 Number@1=1.0e-5 Number@1=123456789012345678901234567890 EndArray@0 
StartArray@0 !! '1' is invalid after a value. Expected either ',', '}', or ']'. LineNumber: 0 | BytePositionInLine: 2.
StartArray@0 !! ']' is an invalid number: a digit is expected after '.'. LineNumber: 0 | BytePositionInLine: 3.
StartArray@0 !! '.' is an invalid start of a value. LineNumber: 0 | BytePositionInLine: 1.
StartArray@0 !! ']' is an invalid number: a digit is expected. LineNumber: 0 | BytePositionInLine: 2.
StartArray@0 !! ']' is an invalid number: a digit is expected in the exponent. LineNumber: 0 | BytePositionInLine: 3.
StartArray@0 !! '+' is an invalid start of a value. LineNumber: 0 | BytePositionInLine: 1.
StartArray@0 Number@1=1 !! '2' is invalid after a value. Expected either ',', '}', or ']'. LineNumber: 0 | BytePositionInLine: 3.
StartArray@0 !! 'x' is invalid after a value. Expected either ',', '}', or ']'. LineNumber: 0 | BytePositionInLine: 2.
-- structure errors
!! The input does not contain any JSON tokens. Expected the document to contain a single JSON value. LineNumber: 0 | BytePositionInLine: 0.
!! The input does not contain any JSON tokens. Expected the document to contain a single JSON value. LineNumber: 0 | BytePositionInLine: 3.
StartArray@0 Number@1=1 !! ']' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 3.
StartArray@0 !! ',' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 1.
StartArray@0 Number@1=1 !! ',' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 3.
StartObject@0 PropertyName@1=a Number@1=1 !! '}' is invalid start of a property name or value. Expected a '"' or '}'. LineNumber: 0 | BytePositionInLine: 7.
StartObject@0 PropertyName@1=a !! '1' is invalid after a property name. Expected a ':'. LineNumber: 0 | BytePositionInLine: 5.
StartObject@0 PropertyName@1=a !! '}' is an invalid start of a value. LineNumber: 0 | BytePositionInLine: 5.
StartObject@0 !! '1' is an invalid start of a property name. Expected a '"'. LineNumber: 0 | BytePositionInLine: 1.
StartObject@0 PropertyName@1=a Number@1=1 !! '"' is invalid after a value. Expected either ',', '}', or ']'. LineNumber: 0 | BytePositionInLine: 7.
StartArray@0 Number@1=1 !! The JSON object is ended by '}', but a ']' was expected. LineNumber: 0 | BytePositionInLine: 2.
StartObject@0 PropertyName@1=a Number@1=1 !! The JSON array is ended by ']', but a '}' was expected. LineNumber: 0 | BytePositionInLine: 6.
StartArray@0 Number@1=1 Number@1=2 !! Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. LineNumber: 0 | BytePositionInLine: 5.
StartObject@0 PropertyName@1=a !! Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. LineNumber: 0 | BytePositionInLine: 5.
Number@0=1 !! '2' is invalid after a single JSON value. Expected end of data. LineNumber: 0 | BytePositionInLine: 2.
StartArray@0 EndArray@0 !! '[' is invalid after a single JSON value. Expected end of data. LineNumber: 0 | BytePositionInLine: 3.
!! ']' is an invalid start of a value. LineNumber: 0 | BytePositionInLine: 0.
!! '' is an invalid literal: expected 'true'. LineNumber: 0 | BytePositionInLine: 3.
!! '1' is an invalid literal: expected 'null'. LineNumber: 0 | BytePositionInLine: 3.
!! 'e' is invalid after a value. Expected either ',', '}', or ']'. LineNumber: 0 | BytePositionInLine: 4.
!! ''' is an invalid start of a value. LineNumber: 0 | BytePositionInLine: 0.
StartObject@0 !! ''' is an invalid start of a property name. Expected a '"'. LineNumber: 0 | BytePositionInLine: 1.
!! The JSON string is not closed: the JSON data ended. LineNumber: 0 | BytePositionInLine: 4.
!! Invalid character within a JSON string: control characters must be escaped. LineNumber: 0 | BytePositionInLine: 2.
!! 'x' is an invalid escapment within a JSON string. The string should be correctly escaped. LineNumber: 0 | BytePositionInLine: 2.
!! 'G' is not a hexadecimal digit of a \u escape. LineNumber: 0 | BytePositionInLine: 5.
!! '"' is not a hexadecimal digit of a \u escape. LineNumber: 0 | BytePositionInLine: 5.
StartArray@0 Number@1=1 Number@1=2 !! 'x' is an invalid start of a value. LineNumber: 2 | BytePositionInLine: 2.
-- options
StartArray@0 Number@1=1 Number@1=2 Number@1=3 EndArray@0 
Comment@0= first StartArray@0 Number@1=1 Comment@1= two  Number@1=2 Comment@1= three Number@1=3 EndArray@0 Comment@0= end  
StartObject@0 PropertyName@1=a Comment@1= x  Comment@1= y  Number@1=1 Comment@1= z  Comment@1= w  PropertyName@1=b Number@1=2 EndObject@0 
StartArray@0 Number@1=1 EndArray@0 !! Expected end of comment, but instead reached end of data. LineNumber: 0 | BytePositionInLine: 11.
StartArray@0 Number@1=1 EndArray@0 !! 'x' is invalid after '/' at the start of a comment. LineNumber: 0 | BytePositionInLine: 5.
StartArray@0 Number@1=1 EndArray@0 !! '/' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 4.
!! '/' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 0.
StartArray@0 Number@1=1 Number@1=2 EndArray@0 
StartObject@0 PropertyName@1=a Number@1=1 EndObject@0 
StartArray@0 !! ',' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 1.
StartArray@0 Number@1=1 !! ',' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 3.
StartObject@0 !! ',' is invalid start of a property name or value. Expected a '"' or '}'. LineNumber: 0 | BytePositionInLine: 1.
StartArray@0 StartArray@1 StartArray@2 Number@3=1 EndArray@2 EndArray@1 EndArray@0 
StartArray@0 StartArray@1 StartArray@2 !! The maximum configured depth of 3 has been exceeded. Cannot read next JSON array. LineNumber: 0 | BytePositionInLine: 3.
StartObject@0 PropertyName@1=a StartObject@1 PropertyName@2=b StartObject@2 PropertyName@3=c Number@3=1 EndObject@2 EndObject@1 EndObject@0 
StartObject@0 PropertyName@1=a StartObject@1 PropertyName@2=b StartObject@2 PropertyName@3=c !! The maximum configured depth of 3 has been exceeded. Cannot read next JSON object. LineNumber: 0 | BytePositionInLine: 15.
True
1011 True
-- values
12 12 12 12 12 12 12 12 12
True 12
-7 -7 -7
False True 3000000000 3000000000
False 1.5 1.5
False 100
True True 200
True 18446744073709551615
123456789.123456789 123456789.12345679
2500000 13
29 0
c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10
3 3
x True False
False False
True True
False False
True Null
EndArray False
-- wrong tokens
Cannot get the value of a token type 'String' as a number.
Cannot get the value of a token type 'String' as a Boolean.
Cannot get the value of a token type 'Number' as a string.
Cannot get the value of a token type 'Number' as a comment.
Cannot get the value of a token type 'True' as a number.
The JSON value is not in a supported Int32 format.
The JSON value is not in a supported Int32 format.
1.5
-- skip
PropertyName a
EndArray@1
Number 5
EndObject@1
EndObject False
EndArray True
Number 3
-- bytes
7 True 17
True StartObject True k True False
True a\nb 3

*/

import System;

using System;
using System.Text;
using System.Text.Json;

class Program
{
    static String Tokens(String json, JsonReaderOptions? options)
    {
        StringBuilder sb = new StringBuilder();
        Utf8JsonReader r = new Utf8JsonReader(json, options);

        try
        {
            while (r.Read())
            {
                sb.Append(r.TokenType + "@" + r.CurrentDepth);

                switch (r.TokenType)
                {
                    case JsonTokenType.PropertyName:
                    case JsonTokenType.String:
                        sb.Append("=" + r.GetString().Replace("\n", "|"));
                        break;

                    case JsonTokenType.Number:
                        sb.Append("=" + r.ValueText);
                        break;

                    case JsonTokenType.Comment:
                        sb.Append("=" + r.GetComment());
                        break;

                    default:
                        break;
                }

                sb.Append(" ");
            }
        }
        catch (JsonException e)
        {
            sb.Append("!! " + e.Message);
        }

        return sb.ToString();
    }

    static String Try(String json)
    {
        return Tokens(json, null);
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("-- tokens");
        Console.WriteLine(Try("{\"a\": [1, 2.5, -3e2, true, false, null, \"x\"], \"b\": {\"c\": {}, \"d\": []}}"));
        Console.WriteLine(Try("[]"));
        Console.WriteLine(Try("  \"top\"  "));
        Console.WriteLine(Try("12"));
        Console.WriteLine(Try("null"));
        Console.WriteLine(Try("[[[1]]]"));
        Console.WriteLine(Try("{\"k\":\"a\\u0042\\n\\t\\\"\\\\\\/\"}"));
        Console.WriteLine(Try("{\"\\u00e9\\ud83d\\ude00\": 1}").Length > 10);

        Console.WriteLine("-- numbers");
        Console.WriteLine(Try("[0, -0, 1e5, 1E+5, 1.0e-5, 123456789012345678901234567890]"));
        Console.WriteLine(Try("[01]"));
        Console.WriteLine(Try("[1.]"));
        Console.WriteLine(Try("[.5]"));
        Console.WriteLine(Try("[-]"));
        Console.WriteLine(Try("[1e]"));
        Console.WriteLine(Try("[+1]"));
        Console.WriteLine(Try("[1 2]"));
        Console.WriteLine(Try("[0x10]"));

        Console.WriteLine("-- structure errors");
        Console.WriteLine(Try(""));
        Console.WriteLine(Try("   "));
        Console.WriteLine(Try("[1,]"));
        Console.WriteLine(Try("[,1]"));
        Console.WriteLine(Try("[1,,2]"));
        Console.WriteLine(Try("{\"a\":1,}"));
        Console.WriteLine(Try("{\"a\" 1}"));
        Console.WriteLine(Try("{\"a\":}"));
        Console.WriteLine(Try("{1:2}"));
        Console.WriteLine(Try("{\"a\":1 \"b\":2}"));
        Console.WriteLine(Try("[1}"));
        Console.WriteLine(Try("{\"a\":1]"));
        Console.WriteLine(Try("[1, 2"));
        Console.WriteLine(Try("{\"a\":"));
        Console.WriteLine(Try("1 2"));
        Console.WriteLine(Try("[] []"));
        Console.WriteLine(Try("]"));
        Console.WriteLine(Try("tru"));
        Console.WriteLine(Try("nul1"));
        Console.WriteLine(Try("truee"));
        Console.WriteLine(Try("'a'"));
        Console.WriteLine(Try("{'a':1}"));
        Console.WriteLine(Try("\"abc"));
        Console.WriteLine(Try("\"a\nb\""));
        Console.WriteLine(Try("\"\\x\""));
        Console.WriteLine(Try("\"\\u12G4\""));
        Console.WriteLine(Try("\"\\u12\""));
        Console.WriteLine(Try("[1,\n  2,\n  x]"));

        Console.WriteLine("-- options");
        JsonReaderOptions comments = new JsonReaderOptions();
        comments.CommentHandling = JsonCommentHandling.Skip;
        Console.WriteLine(Tokens("// first\n[1, /* two */ 2, // three\n 3] /* end */", comments));
        comments.CommentHandling = JsonCommentHandling.Allow;
        Console.WriteLine(Tokens("// first\n[1, /* two */ 2, // three\n 3] /* end */", comments));
        Console.WriteLine(Tokens("{\"a\" /* x */ : /* y */ 1 /* z */ , /* w */ \"b\":2}", comments));
        Console.WriteLine(Tokens("[1] /* open", comments));
        Console.WriteLine(Tokens("[1] /x", comments));
        Console.WriteLine(Try("[1] // comment"));
        Console.WriteLine(Try("/* c */ [1]"));

        JsonReaderOptions trailing = new JsonReaderOptions();
        trailing.AllowTrailingCommas = true;
        Console.WriteLine(Tokens("[1, 2, ]", trailing));
        Console.WriteLine(Tokens("{\"a\": 1, }", trailing));
        Console.WriteLine(Tokens("[,]", trailing));
        Console.WriteLine(Tokens("[1,, ]", trailing));
        Console.WriteLine(Tokens("{,}", trailing));

        JsonReaderOptions depth = new JsonReaderOptions();
        depth.MaxDepth = 3;
        Console.WriteLine(Tokens("[[[1]]]", depth));
        Console.WriteLine(Tokens("[[[[1]]]]", depth));
        Console.WriteLine(Tokens("{\"a\":{\"b\":{\"c\":1}}}", depth));
        Console.WriteLine(Tokens("{\"a\":{\"b\":{\"c\":{}}}}", depth));
        String deep = "";

        for (Int32 k = 0; k < 64; k++)
            deep += "[";

        Console.WriteLine(Try(deep + "1" + deep.Replace("[", "]")).Length > 100);
        Console.WriteLine(Try(deep + "[1" + deep.Replace("[", "]") + "]").Length + " " + (Try(deep + "[1]" + deep.Replace("[", "]")).IndexOf("depth of 64") > 0));

        Console.WriteLine("-- values");
        Utf8JsonReader v = new Utf8JsonReader("[12, -7, 3000000000, 1.5, 1e2, 200, 18446744073709551615, 123456789.123456789, \"2024-02-29T13:05:09.25Z\", \"2024-02-29\", \"c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10\", \"AQID\", \"x\", true, false, null]");
        v.Read();
        v.Read();
        Console.WriteLine(v.GetInt32() + " " + v.GetInt64() + " " + v.GetDouble() + " " + v.GetDecimal() + " " + v.GetByte() + " " + v.GetInt16() + " " + v.GetUInt32() + " " + v.GetUInt64() + " " + v.GetSingle());
        Int32 i32;
        Console.WriteLine(v.TryGetInt32(out i32) + " " + i32);
        v.Read();
        Console.WriteLine(v.GetInt32() + " " + v.GetSByte() + " " + v.GetInt16());
        v.Read();
        Int32 big;
        UInt8 small;
        UInt32 u32;
        Int16 i16;
        UInt64 u64;
        Console.WriteLine(v.TryGetInt32(out big) + " " + v.TryGetUInt32(out u32) + " " + v.GetInt64() + " " + v.GetUInt32());
        v.Read();
        Console.WriteLine(v.TryGetInt32(out big) + " " + v.GetDouble() + " " + v.GetDecimal());
        v.Read();
        Console.WriteLine(v.TryGetInt32(out big) + " " + v.GetDouble());
        v.Read();
        Console.WriteLine(v.TryGetByte(out small) + " " + v.TryGetInt16(out i16) + " " + small);
        v.Read();
        Console.WriteLine(v.TryGetUInt64(out u64) + " " + v.GetUInt64());
        v.Read();
        Console.WriteLine(v.GetDecimal() + " " + v.GetDouble());
        v.Read();
        Console.WriteLine(v.GetDateTime().Ticks % 10000000 + " " + v.GetDateTime().Hour);
        v.Read();
        Console.WriteLine(v.GetDateTime().Day + " " + v.GetDateTime().Hour);
        v.Read();
        Console.WriteLine(v.GetGuid());
        v.Read();
        UInt8[] bytes = v.GetBytesFromBase64();
        Console.WriteLine(bytes.Length + " " + bytes[2]);
        v.Read();
        Console.WriteLine(v.GetString() + " " + v.ValueTextEquals("x") + " " + v.ValueTextEquals("y"));
        DateTime dt;
        Guid g;
        Console.WriteLine(v.TryGetDateTime(out dt) + " " + v.TryGetGuid(out g));
        v.Read();
        Console.WriteLine(v.GetBoolean() + " " + v.TokenType);
        v.Read();
        Console.WriteLine(v.GetBoolean() + " " + v.TokenType);
        v.Read();
        Console.WriteLine((v.GetString() == null) + " " + v.TokenType);
        v.Read();
        Console.WriteLine(v.TokenType + " " + v.Read());

        Console.WriteLine("-- wrong tokens");
        Utf8JsonReader w = new Utf8JsonReader("[\"s\", 1, true, 99999999999, 1.5]");
        w.Read();
        w.Read();

        try { w.GetInt32(); } catch (InvalidOperationException e) { Console.WriteLine(e.Message); }

        try { w.GetBoolean(); } catch (InvalidOperationException e) { Console.WriteLine(e.Message); }

        w.Read();

        try { w.GetString(); } catch (InvalidOperationException e) { Console.WriteLine(e.Message); }

        try { w.GetComment(); } catch (InvalidOperationException e) { Console.WriteLine(e.Message); }

        w.Read();

        try { w.GetInt32(); } catch (InvalidOperationException e) { Console.WriteLine(e.Message); }

        w.Read();

        try { w.GetInt32(); } catch (FormatException e) { Console.WriteLine(e.Message); }

        w.Read();

        try { w.GetInt32(); } catch (FormatException e) { Console.WriteLine(e.Message); }

        Console.WriteLine(w.GetDouble());

        Console.WriteLine("-- skip");
        Utf8JsonReader s = new Utf8JsonReader("{\"a\": [1, {\"b\": [2, 3]}, 4], \"c\": 5, \"d\": {\"e\": 6}}");
        s.Read();
        s.Read();
        Console.WriteLine(s.TokenType + " " + s.GetString());
        s.Read();
        s.Skip();
        Console.WriteLine(s.TokenType + "@" + s.CurrentDepth);
        s.Read();
        s.Read();
        Console.WriteLine(s.TokenType + " " + s.GetInt32());
        s.Read();
        s.Skip();
        Console.WriteLine(s.TokenType + "@" + s.CurrentDepth);
        s.Read();
        Console.WriteLine(s.TokenType + " " + s.Read());
        s = new Utf8JsonReader("{\"a\": [1, 2], \"b\": 3}");
        s.Read();
        s.Read();
        s.Skip();
        Console.WriteLine(s.TokenType + " " + s.TrySkip());
        s.Read();
        s.Skip();
        Console.WriteLine(s.TokenType + " " + s.GetInt32());

        Console.WriteLine("-- bytes");
        UInt8[] data = Encoding.UTF8.GetBytes("{\"k\":\"h\u00E9llo \u4E2D\"}");
        Utf8JsonReader b = new Utf8JsonReader(data);
        b.Read();
        b.Read();
        b.Read();
        Console.WriteLine(b.GetString().Length + " " + (b.GetString()[1] == '\u00E9') + " " + b.BytesConsumed);
        UInt8[] withBom = new UInt8[data.Length + 3];
        withBom[0] = 0xEF;
        withBom[1] = 0xBB;
        withBom[2] = 0xBF;

        for (Int32 k = 0; k < data.Length; k++)
            withBom[k + 3] = data[k];

        Utf8JsonReader c = new Utf8JsonReader(withBom);
        Console.WriteLine(c.Read() + " " + c.TokenType + " " + c.Read() + " " + c.GetString() + " " + c.ValueTextEquals("k") + " " + c.ValueIsEscaped);
        Utf8JsonReader e2 = new Utf8JsonReader("\"a\\nb\"");
        e2.Read();
        Console.WriteLine(e2.ValueIsEscaped + " " + e2.ValueText + " " + e2.GetString().Length);
    }
}
