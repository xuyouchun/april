// JsonDocument and JsonElement: parsing, the kinds, the properties and the items, the values, the raw text, the errors, WriteTo.

/* EXPECT

-- kinds
Object
name:String age:Number score:Number ok:True no:False nothing:Null tags:Array empty:Object none:Array dup:Number dup:Number when:String id:String data:String big:Number exp:Number 
Undefined
-- values
AnnB 31 91.5 True False
True 31 31 31 31 1500
13 c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10 3
True 31 False False
2
True False True
-- navigation
3 a 3
String String Object 
False Undefined True 31
False 0
-- text
"Ann\u0042" AnnB 31 1.5e3 12345678901234567890123
["a", "b", {"deep": [1, [2, 3]]}]
True False [] {"deep": [1, [2, 3]]}
-- write
["a","b",{"deep":[1,[2,3]]}]
{"name":"AnnB","age":31,"score":91.5,"ok":true,"no":false,"nothing":null,"tags":["a","b",{"deep":[1,[2,3]]}],"empty":{},"none":[],"dup":1,"dup":2,"when":"2024-02-29T13:05:09Z","id":"c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10","data":"AQID","big":12345678901234567890123,"exp":1.5e3}
-- sources
2 1 True
top 12 Null
2
2 EndArray
-- errors
string as number: InvalidOperationException The requested operation requires an element of type 'Number', but the target element has type 'String'.
number as string: InvalidOperationException The requested operation requires an element of type 'String', but the target element has type 'Number'.
number as bool: InvalidOperationException The requested operation requires an element of type 'True or False', but the target element has type 'Number'.
array as object: InvalidOperationException The requested operation requires an element of type 'Object', but the target element has type 'Array'.
object as array: InvalidOperationException The requested operation requires an element of type 'Array', but the target element has type 'Object'.
enumerate wrong: InvalidOperationException The requested operation requires an element of type 'Array', but the target element has type 'Number'.
enumerate object wrong: InvalidOperationException The requested operation requires an element of type 'Object', but the target element has type 'Array'.
missing property: KeyNotFoundException The property 'zz' was not found.
not an int: FormatException The JSON value is not in a supported Int32 format.
out of range: OutOfRangeException
default element: InvalidOperationException The JsonElement is not a value: it is the default one.
bad date: FormatException The JSON value is not in a supported DateTime format.
bad guid: FormatException The JSON value is not in a supported Guid format.
bad base64: FormatException The JSON value is not in a supported base 64 format.
number as date: InvalidOperationException The requested operation requires an element of type 'String', but the target element has type 'Number'.
malformed: JsonException '}' is an invalid start of a value. LineNumber: 0 | BytePositionInLine: 6.
empty: JsonException The input does not contain any JSON tokens. Expected the document to contain a single JSON value. LineNumber: 0 | BytePositionInLine: 0.
trailing: JsonException 'x' is invalid after a single JSON value. Expected end of data. LineNumber: 0 | BytePositionInLine: 4.
comments: JsonException '/' is invalid start of a value. LineNumber: 0 | BytePositionInLine: 4.
two values: JsonException '2' is invalid after a single JSON value. Expected end of data. LineNumber: 0 | BytePositionInLine: 2.
The JsonDocument does not allow the comments as nodes: use Skip or Disallow.
depth: JsonException The maximum configured depth of 2 has been exceeded. Cannot read next JSON array. LineNumber: 0 | BytePositionInLine: 2.
disposed: ObjectDisposedException
2 2 True

*/

import System;

using System;
using System.IO;
using System.Collections;
using System.Text;
using System.Text.Json;

class Program
{
    static Void Fails(String name, Action body)
    {
        try
        {
            body();
            Console.WriteLine(name + ": no error");
        }
        catch (ObjectDisposedException)
        {
            Console.WriteLine(name + ": ObjectDisposedException");
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine(name + ": InvalidOperationException " + e.Message);
        }
        catch (FormatException e)
        {
            Console.WriteLine(name + ": FormatException " + e.Message);
        }
        catch (KeyNotFoundException e)
        {
            Console.WriteLine(name + ": KeyNotFoundException " + e.Message);
        }
        catch (JsonException e)
        {
            Console.WriteLine(name + ": JsonException " + e.Message);
        }
        catch (OutOfRangeException)
        {
            Console.WriteLine(name + ": OutOfRangeException");
        }
    }

    [EntryPoint]
    public static void Main()
    {
        String text = "{ \"name\": \"Ann\\u0042\", \"age\": 31, \"score\": 91.5, \"ok\": true, \"no\": false, \"nothing\": null, \"tags\": [\"a\", \"b\", {\"deep\": [1, [2, 3]]}], \"empty\": {}, \"none\": [], \"dup\": 1, \"dup\": 2, \"when\": \"2024-02-29T13:05:09Z\", \"id\": \"c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10\", \"data\": \"AQID\", \"big\": 12345678901234567890123, \"exp\": 1.5e3 }";
        JsonDocument doc = JsonDocument.Parse(text);
        JsonElement root = doc.RootElement;

        Console.WriteLine("-- kinds");
        Console.WriteLine(root.ValueKind);

        foreach (JsonProperty p in root.EnumerateObject())
            Console.Write(p.Name + ":" + p.Value.ValueKind + " ");

        Console.WriteLine();
        Console.WriteLine(default(JsonElement).ValueKind);

        Console.WriteLine("-- values");
        Console.WriteLine(root.GetProperty("name").GetString() + " " + root.GetProperty("age").GetInt32() + " " + root.GetProperty("score").GetDouble() + " " + root.GetProperty("ok").GetBoolean() + " " + root.GetProperty("no").GetBoolean());
        Console.WriteLine((root.GetProperty("nothing").GetString() == null) + " " + root.GetProperty("age").GetInt64() + " " + root.GetProperty("age").GetDecimal() + " " + root.GetProperty("age").GetByte() + " " + root.GetProperty("age").GetSingle() + " " + root.GetProperty("exp").GetDouble());
        Console.WriteLine(root.GetProperty("when").GetDateTime().Hour + " " + root.GetProperty("id").GetGuid() + " " + root.GetProperty("data").GetBytesFromBase64().Length);
        Int32 n;
        Int64 big64;
        Console.WriteLine(root.GetProperty("age").TryGetInt32(out n) + " " + n + " " + root.GetProperty("score").TryGetInt32(out n) + " " + root.GetProperty("big").TryGetInt64(out big64));
        Console.WriteLine(root.GetProperty("dup").GetInt32());
        Console.WriteLine(root.GetProperty("name").ValueEquals("AnnB") + " " + root.GetProperty("name").ValueEquals("Ann") + " " + root.GetProperty("nothing").ValueEquals(null));

        Console.WriteLine("-- navigation");
        JsonElement tags = root.GetProperty("tags");
        Console.WriteLine(tags.GetArrayLength() + " " + tags[0].GetString() + " " + tags[2].GetProperty("deep")[1][1].GetInt32());

        foreach (JsonElement item in tags.EnumerateArray())
            Console.Write(item.ValueKind + " ");

        Console.WriteLine();
        JsonElement missing;
        Console.WriteLine(root.TryGetProperty("zz", out missing) + " " + missing.ValueKind + " " + root.TryGetProperty("age", out missing) + " " + missing.GetInt32());
        Console.WriteLine(root.GetProperty("empty").EnumerateObject().MoveNext() + " " + root.GetProperty("none").GetArrayLength());

        Console.WriteLine("-- text");
        Console.WriteLine(root.GetProperty("name").GetRawText() + " " + root.GetProperty("name").ToString() + " " + root.GetProperty("age").GetRawText() + " " + root.GetProperty("exp").GetRawText() + " " + root.GetProperty("big").ToString());
        Console.WriteLine(root.GetProperty("tags").GetRawText());
        Console.WriteLine(root.GetProperty("ok").ToString() + " " + root.GetProperty("no").ToString() + " [" + root.GetProperty("nothing").ToString() + "] " + root.GetProperty("tags")[2].ToString());

        Console.WriteLine("-- write");
        StringWriter sw = new StringWriter();
        Utf8JsonWriter w = new Utf8JsonWriter(sw);
        root.GetProperty("tags").WriteTo(w);
        w.Flush();
        Console.WriteLine(sw.ToString());
        StringWriter sw2 = new StringWriter();
        Utf8JsonWriter w2 = new Utf8JsonWriter(sw2);
        doc.WriteTo(w2);
        w2.Flush();
        Console.WriteLine(sw2.ToString());

        Console.WriteLine("-- sources");
        Console.WriteLine(JsonDocument.Parse("[1,2]").RootElement.GetArrayLength() + " " + JsonDocument.Parse(Encoding.UTF8.GetBytes("{\"a\":\"é\"}")).RootElement.GetProperty("a").GetString().Length + " " + JsonDocument.Parse(new MemoryStream(Encoding.UTF8.GetBytes("true"))).RootElement.GetBoolean());
        Console.WriteLine(JsonDocument.Parse("\"top\"").RootElement.GetString() + " " + JsonDocument.Parse("12").RootElement.GetInt32() + " " + JsonDocument.Parse("null").RootElement.ValueKind);
        JsonDocumentOptions comments = new JsonDocumentOptions();
        comments.CommentHandling = JsonCommentHandling.Skip;
        comments.AllowTrailingCommas = true;
        Console.WriteLine(JsonDocument.Parse("[1, /* two */ 2, ] // end", comments).RootElement.GetArrayLength());
        JsonReaderOptions ro = new JsonReaderOptions();
        Utf8JsonReader reader = new Utf8JsonReader("{\"x\": [1, 2], \"y\": 3}");
        reader.Read();
        reader.Read();
        reader.Read();
        JsonDocument part = JsonDocument.ParseValue(reader);
        Console.WriteLine(part.RootElement.GetArrayLength() + " " + reader.TokenType);

        Console.WriteLine("-- errors");
        JsonElement arr = JsonDocument.Parse("[1, \"s\", true, {\"a\": 1.5}]").RootElement;
        Fails("string as number", () => arr[1].GetInt32());
        Fails("number as string", () => arr[0].GetString());
        Fails("number as bool", () => arr[0].GetBoolean());
        Fails("array as object", () => arr.GetProperty("a"));
        Fails("object as array", () => arr[3].GetArrayLength());
        Fails("enumerate wrong", () => arr[0].EnumerateArray());
        Fails("enumerate object wrong", () => arr.EnumerateObject());
        Fails("missing property", () => arr[3].GetProperty("zz"));
        Fails("not an int", () => arr[3].GetProperty("a").GetInt32());
        Fails("out of range", () => arr[9].GetInt32());
        Fails("default element", () => default(JsonElement).GetInt32());
        Fails("bad date", () => arr[1].GetDateTime());
        Fails("bad guid", () => arr[1].GetGuid());
        Fails("bad base64", () => arr[1].GetBytesFromBase64());
        Fails("number as date", () => arr[0].GetDateTime());
        Fails("malformed", () => JsonDocument.Parse("{\"a\": }"));
        Fails("empty", () => JsonDocument.Parse(""));
        Fails("trailing", () => JsonDocument.Parse("[1] x"));
        Fails("comments", () => JsonDocument.Parse("[1] // c"));
        Fails("two values", () => JsonDocument.Parse("1 2"));

        JsonDocumentOptions allow = new JsonDocumentOptions();
        allow.CommentHandling = JsonCommentHandling.Allow;

        try
        {
            JsonDocument.Parse("[1]", allow);
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(e.Message);
        }

        JsonDocumentOptions depth = new JsonDocumentOptions();
        depth.MaxDepth = 2;
        Fails("depth", () => JsonDocument.Parse("[[[1]]]", depth));

        JsonDocument gone = JsonDocument.Parse("[1]");
        gone.Dispose();
        Fails("disposed", () => gone.RootElement.ValueKind.ToString());

        JsonException je = null;

        try
        {
            JsonDocument.Parse("[1,\n  2,\n  bad]");
        }
        catch (JsonException e)
        {
            je = e;
        }

        Console.WriteLine(je.LineNumber + " " + je.BytePositionInLine + " " + (je.Path == null));
    }
}
