// Utf8JsonWriter: the tokens, the escapes of the encoders, the numbers, the indentation, the checks of the order, the output (stream, text).

/* EXPECT

-- structure
{"s":"text","i":42,"l":9000000000,"d":1.5,"m":2.50,"t":true,"f":false,"n":null,"a":[1,"x",true,null,{},[]],"o":{"k":"v"}}
"top"
7
null
[]
-- indented
{
  "name": "Ann",
  "list": [
    1,
    {
      "a": 1,
      "empty": []
    },
    [
      2
    ]
  ],
  "e": {}
}
{<CR>
<TAB>"a": [<CR>
<TAB><TAB>1<CR>
<TAB>]<CR>
}
-- escapes
"a\u0022b\\c/d\n\r\t\b\f\u0001 \u003C\u0026\u003E\u0027\u002B\u0060~ \u00E9\u4E2D\u007F\u2028"
"a\"b\\c/d\n\r\t\b\f\u0001 <&>'+`~ é中\u007F\u2028"
"\uD83D\uDE00"
4
"x\uD800y"
{"na\u0022me\n":"v"}
\u003Ca href=\u0027x\u0027\u003E\u00E9\u003C/a\u003E <a href='x'>é</a> TrueFalseFalse
-- numbers
[0,-1,2147483647,4294967295,-9223372036854775808,18446744073709551615,1,0.1,-2.5E-05,1E+20,123456789.12345679,1.5,79228162514264337593543950335,0.0000001]
NaN: ArgumentException Writing NaN is not valid JSON: a number is finite.
Infinity: ArgumentException Writing Infinity is not valid JSON: a number is finite.
float NaN: ArgumentException Writing NaN is not valid JSON: a number is finite.
-- dates, guids, bytes
["2024-02-29T13:05:09Z","2024-02-29T13:05:09.1234567Z","2024-02-29T13:05:09.5Z","2024-01-02T00:00:00Z","c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10","AQIDBA=="]
-- raw and comments
{"raw":{"x": [1,   2]}/* note *|,"n":1.50}
[
  /*c1*|
  1
  /*c2*|
]
raw empty: ArgumentException The raw JSON is not valid: The input does not contain any JSON tokens. Expected the document to contain a single JSON value. LineNumber: 0 | BytePositionInLine: 0.
raw two: ArgumentException The raw JSON is not valid: '2' is invalid after a single JSON value. Expected end of data. LineNumber: 0 | BytePositionInLine: 2.
raw bad: ArgumentException The raw JSON is not valid: Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. LineNumber: 0 | BytePositionInLine: 1.
raw open: ArgumentException The raw JSON is not valid: Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. LineNumber: 0 | BytePositionInLine: 2.
comment end: ArgumentException The comment cannot contain '*|'.
{bad
-- checks
end without start: InvalidOperationException Cannot write the end of an object: there is none open.
array ended as object: InvalidOperationException Cannot write the end of an object: the one that is open is an array.
object ended as array: InvalidOperationException Cannot write the end of an array: the one that is open is an object.
value without name: InvalidOperationException Cannot write a value in an object without a property name.
name in array: InvalidOperationException Cannot write a property name: it needs an object.
name twice: InvalidOperationException Cannot write a property name after a property name: the value is missing.
name without value: InvalidOperationException Cannot write the end of an object: a property name has no value.
two values: InvalidOperationException Cannot write more than one value at the top: the document has its value.
value after end: InvalidOperationException Cannot write more than one value at the top: the document has its value.
null name: ArgumentException propertyName
extra end: InvalidOperationException Cannot write the end of an object: there is none open.
{"x",1}
12
[[]]
The JSON writer cannot go deeper than the maximum depth of 2.
-- output
1 24 0 0
0 0 25 25
{"k":"h\u00E9llo \u4E2D"}
48 69
[1]
disposed
{"a":1
{"a":1,"b":2}

*/

import System;

using System;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

class Program
{
    static String Write(JsonWriterOptions? options, Action<Utf8JsonWriter> body)
    {
        StringWriter sw = new StringWriter();
        Utf8JsonWriter w = new Utf8JsonWriter(sw, options);
        body(w);
        w.Flush();

        // The comments end by the characters that end a comment of the code of the test: they are written as *|.
        return sw.ToString().Replace("*/", "*|");
    }

    static JsonWriterOptions Indented()
    {
        JsonWriterOptions o = new JsonWriterOptions();
        o.Indented = true;
        return o;
    }

    static Void Fails(String name, Action<Utf8JsonWriter> body)
    {
        try
        {
            Console.WriteLine(name + ": no error " + Write(null, body));
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine(name + ": InvalidOperationException " + e.Message.Replace("*/", "*|"));
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(name + ": ArgumentException " + e.Message.Replace("*/", "*|"));
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("-- structure");
        Console.WriteLine(Write(null, w =>
        {
            w.WriteStartObject();
            w.WriteString("s", "text");
            w.WriteNumber("i", 42);
            w.WriteNumber("l", 9000000000L);
            w.WriteNumber("d", 1.5);
            w.WriteNumber("m", 2.50m);
            w.WriteBoolean("t", true);
            w.WriteBoolean("f", false);
            w.WriteNull("n");
            w.WriteStartArray("a");
            w.WriteNumberValue(1);
            w.WriteStringValue("x");
            w.WriteBooleanValue(true);
            w.WriteNullValue();
            w.WriteStartObject();
            w.WriteEndObject();
            w.WriteStartArray();
            w.WriteEndArray();
            w.WriteEndArray();
            w.WriteStartObject("o");
            w.WritePropertyName("k");
            w.WriteStringValue("v");
            w.WriteEndObject();
            w.WriteEndObject();
        }));
        Console.WriteLine(Write(null, w => w.WriteStringValue("top")));
        Console.WriteLine(Write(null, w => w.WriteNumberValue(7)));
        Console.WriteLine(Write(null, w => w.WriteNullValue()));
        Console.WriteLine(Write(null, w => { w.WriteStartArray(); w.WriteEndArray(); }));

        Console.WriteLine("-- indented");
        Console.WriteLine(Write(Indented(), w =>
        {
            w.WriteStartObject();
            w.WriteString("name", "Ann");
            w.WriteStartArray("list");
            w.WriteNumberValue(1);
            w.WriteStartObject();
            w.WriteNumber("a", 1);
            w.WriteStartArray("empty");
            w.WriteEndArray();
            w.WriteEndObject();
            w.WriteStartArray();
            w.WriteNumberValue(2);
            w.WriteEndArray();
            w.WriteEndArray();
            w.WriteStartObject("e");
            w.WriteEndObject();
            w.WriteEndObject();
        }));
        JsonWriterOptions tabs = Indented();
        tabs.IndentCharacter = '\t';
        tabs.IndentSize = 1;
        tabs.NewLine = "\r\n";
        Console.WriteLine(Write(tabs, w => { w.WriteStartObject(); w.WriteStartArray("a"); w.WriteNumberValue(1); w.WriteEndArray(); w.WriteEndObject(); }).Replace("\r", "<CR>").Replace("\t", "<TAB>"));

        Console.WriteLine("-- escapes");
        String text = "a\"b\\c/d\n\r\t\b\f\u0001 <&>'+`~ é中\u007F ";
        Console.WriteLine(Write(null, w => w.WriteStringValue(text)));

        JsonWriterOptions relaxed = new JsonWriterOptions();
        relaxed.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        Console.WriteLine(Write(relaxed, w => w.WriteStringValue(text)));
        Console.WriteLine(Write(null, w => w.WriteStringValue("😀")));
        Console.WriteLine(Write(relaxed, w => w.WriteStringValue("😀")).Length);
        Console.WriteLine(Write(null, w => w.WriteStringValue("x" + ((Char)0xD800).ToString() + "y")));
        Console.WriteLine(Write(null, w => { w.WriteStartObject(); w.WriteString("na\"me\n", "v"); w.WriteEndObject(); }));
        Console.WriteLine(JavaScriptEncoder.Default.Encode("<a href='x'>é</a>") + " " + JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode("<a href='x'>é</a>") + " " + JavaScriptEncoder.Default.WillEncode('<') + JavaScriptEncoder.Default.WillEncode('a') + JavaScriptEncoder.UnsafeRelaxedJsonEscaping.WillEncode('<'));

        Console.WriteLine("-- numbers");
        Console.WriteLine(Write(null, w =>
        {
            w.WriteStartArray();
            w.WriteNumberValue(0);
            w.WriteNumberValue(-1);
            w.WriteNumberValue(2147483647);
            w.WriteNumberValue(4294967295U);
            w.WriteNumberValue(-9223372036854775808L);
            w.WriteNumberValue(18446744073709551615UL);
            w.WriteNumberValue(1.0);
            w.WriteNumberValue(0.1);
            w.WriteNumberValue(-2.5E-5);
            w.WriteNumberValue(1e20);
            w.WriteNumberValue(123456789.123456789);
            w.WriteNumberValue(1.5f);
            w.WriteNumberValue(79228162514264337593543950335m);
            w.WriteNumberValue(0.0000001m);
            w.WriteEndArray();
        }));
        Fails("NaN", w => w.WriteNumberValue(Double.NaN));
        Fails("Infinity", w => w.WriteNumberValue(Double.PositiveInfinity));
        Fails("float NaN", w => w.WriteNumberValue(Single.NaN));

        Console.WriteLine("-- dates, guids, bytes");
        DateTime d1 = new DateTime(2024, 2, 29, 13, 5, 9);
        Console.WriteLine(Write(null, w =>
        {
            w.WriteStartArray();
            w.WriteStringValue(d1);
            w.WriteStringValue(d1.AddTicks(1234567));
            w.WriteStringValue(d1.AddTicks(5000000));
            w.WriteStringValue(new DateTime(2024, 1, 2));
            w.WriteStringValue(Guid.Parse("c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10"));
            w.WriteBase64StringValue(new UInt8[] { 1, 2, 3, 4 });
            w.WriteEndArray();
        }));

        Console.WriteLine("-- raw and comments");
        Console.WriteLine(Write(null, w =>
        {
            w.WriteStartObject();
            w.WritePropertyName("raw");
            w.WriteRawValue("{\"x\": [1,   2]}");
            w.WriteCommentValue(" note ");
            w.WritePropertyName("n");
            w.WriteRawValue("1.50");
            w.WriteEndObject();
        }));
        Console.WriteLine(Write(Indented(), w =>
        {
            w.WriteStartArray();
            w.WriteCommentValue("c1");
            w.WriteNumberValue(1);
            w.WriteCommentValue("c2");
            w.WriteEndArray();
        }));
        Fails("raw empty", w => w.WriteRawValue(""));
        Fails("raw two", w => w.WriteRawValue("1 2"));
        Fails("raw bad", w => w.WriteRawValue("{"));
        Fails("raw open", w => w.WriteRawValue("[1"));
        Fails("comment end", w => w.WriteCommentValue("a */ b"));
        Console.WriteLine(Write(null, w => w.WriteRawValue("{bad", true)));

        Console.WriteLine("-- checks");
        Fails("end without start", w => w.WriteEndObject());
        Fails("array ended as object", w => { w.WriteStartArray(); w.WriteEndObject(); });
        Fails("object ended as array", w => { w.WriteStartObject(); w.WriteEndArray(); });
        Fails("value without name", w => { w.WriteStartObject(); w.WriteStringValue("x"); });
        Fails("name in array", w => { w.WriteStartArray(); w.WritePropertyName("x"); });
        Fails("name twice", w => { w.WriteStartObject(); w.WritePropertyName("a"); w.WritePropertyName("b"); });
        Fails("name without value", w => { w.WriteStartObject(); w.WritePropertyName("a"); w.WriteEndObject(); });
        Fails("two values", w => { w.WriteNumberValue(1); w.WriteNumberValue(2); });
        Fails("value after end", w => { w.WriteStartArray(); w.WriteEndArray(); w.WriteStartArray(); });
        Fails("null name", w => { w.WriteStartObject(); w.WritePropertyName(null); });
        Fails("extra end", w => { w.WriteStartObject(); w.WriteEndObject(); w.WriteEndObject(); });

        JsonWriterOptions skip = new JsonWriterOptions();
        skip.SkipValidation = true;
        Console.WriteLine(Write(skip, w => { w.WriteStartObject(); w.WriteStringValue("x"); w.WriteNumberValue(1); w.WriteEndObject(); }));
        Console.WriteLine(Write(skip, w => { w.WriteNumberValue(1); w.WriteNumberValue(2); }));

        JsonWriterOptions limit = new JsonWriterOptions();
        limit.MaxDepth = 2;
        Console.WriteLine(Write(limit, w => { w.WriteStartArray(); w.WriteStartArray(); w.WriteEndArray(); w.WriteEndArray(); }));

        try
        {
            Write(limit, w => { w.WriteStartArray(); w.WriteStartArray(); w.WriteStartArray(); });
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine(e.Message);
        }

        Console.WriteLine("-- output");
        MemoryStream ms = new MemoryStream();
        Utf8JsonWriter sw = new Utf8JsonWriter(ms);
        sw.WriteStartObject();
        sw.WriteString("k", "héllo 中");
        Console.WriteLine(sw.CurrentDepth + " " + sw.BytesPending + " " + sw.BytesCommitted + " " + ms.Length);
        sw.WriteEndObject();
        sw.Flush();
        Console.WriteLine(sw.CurrentDepth + " " + sw.BytesPending + " " + sw.BytesCommitted + " " + ms.Length);
        Console.WriteLine(Encoding.UTF8.GetString(ms.ToArray()));
        Console.WriteLine(ms.ToArray()[10] + " " + ms.ToArray()[11]);

        // The writer is used for another document, and disposed.
        MemoryStream ms2 = new MemoryStream();
        sw.Reset(ms2);
        sw.WriteStartArray();
        sw.WriteNumberValue(1);
        sw.WriteEndArray();
        sw.Dispose();
        Console.WriteLine(Encoding.UTF8.GetString(ms2.ToArray()));

        try
        {
            sw.Flush();
        }
        catch (ObjectDisposedException)
        {
            Console.WriteLine("disposed");
        }

        // The text that is written before the end is there when the writer is flushed (the document is not complete).
        StringWriter partial = new StringWriter();
        Utf8JsonWriter pw = new Utf8JsonWriter(partial);
        pw.WriteStartObject();
        pw.WriteNumber("a", 1);
        pw.Flush();
        Console.WriteLine(partial.ToString());
        pw.WriteNumber("b", 2);
        pw.WriteEndObject();
        pw.Flush();
        Console.WriteLine(partial.ToString());
    }
}
