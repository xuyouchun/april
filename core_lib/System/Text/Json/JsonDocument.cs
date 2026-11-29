/*
 *  System.dll
 *
 *  JsonDocument: a JSON text that is read into a tree that is read only: JsonElement is a value of it, JsonProperty a property of an object.
 */

namespace Text.Json;

using Collections;
using IO;

////////// ////////// ////////// ////////// //////////

// A node of the tree of a document.
internal class JsonData
{
    public JsonValueKind Kind;

    // The place of the value in the text of the document (a string has its quotation marks).
    public Int32 Start;
    public Int32 End;

    // The text of the document.
    public String Source = "";

    // The characters of a string, decoded (the escapes).
    public String Text = "";

    // The items of an array, or the values of an object with their names.
    public List<JsonData>? Items;
    public List<String>? Names;
}

////////// ////////// ////////// ////////// //////////

public sealed class JsonDocument : IDisposable
{
    internal JsonDocument(String source, JsonData root)
    {
        __source = source;
        __root = root;
    }

    // ---- Reading a document

    public static JsonDocument Parse(String json) => Parse(json, null);

    public static JsonDocument Parse(String json, JsonDocumentOptions? options)
    {
        if (json == null)
            throw new ArgumentException("json");

        JsonReaderOptions readerOptions = options == null ? new JsonReaderOptions() : options.ToReaderOptions();
        JsonTokenizer tokenizer = new JsonTokenizer(json, readerOptions);

        if (!tokenizer.Read())
            throw tokenizer.MakeError("The input does not contain any JSON tokens. Expected the document to contain a single JSON value.", 0);

        JsonData root = JsonTree.ReadValue(tokenizer);

        if (tokenizer.Read())
            throw tokenizer.MakeError("'" + json[tokenizer.Start] + "' is invalid after a single JSON value. Expected end of data.", tokenizer.Start);

        return new JsonDocument(json, root);
    }

    public static JsonDocument Parse(UInt8[] utf8Json) => Parse(utf8Json, null);

    public static JsonDocument Parse(UInt8[] utf8Json, JsonDocumentOptions? options)
    {
        if (utf8Json == null)
            throw new ArgumentException("utf8Json");

        return Parse(Encoding.UTF8.GetString(utf8Json), options);
    }

    public static JsonDocument Parse(Stream utf8Json) => Parse(utf8Json, null);

    public static JsonDocument Parse(Stream utf8Json, JsonDocumentOptions? options)
    {
        if (utf8Json == null)
            throw new ArgumentException("utf8Json");

        MemoryStream copy = new MemoryStream();
        utf8Json.CopyTo(copy);
        return Parse(copy.ToArray(), options);
    }

    // The value that the reader is on (the reader reads it to its end).
    public static JsonDocument ParseValue(Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.None && !reader.Read())
            throw new JsonException("The reader has no value.");

        if (reader.TokenType == JsonTokenType.PropertyName)
            reader.Read();

        JsonTokenizer tokenizer = reader.Tokenizer;
        Int32 start = tokenizer.Start;
        JsonData root = JsonTree.ReadValueFrom(tokenizer);
        return new JsonDocument(tokenizer.Text, root);
    }

    public JsonElement RootElement
    {
        get
        {
            __CheckDisposed();
            return new JsonElement(__root);
        }
    }

    internal String Source => __source;

    internal Void __CheckDisposed()
    {
        if (__disposed)
            throw new ObjectDisposedException("JsonDocument");
    }

    public Void WriteTo(Utf8JsonWriter writer)
    {
        RootElement.WriteTo(writer);
    }

    // The elements of a document are not used after it is disposed.
    public Void Dispose()
    {
        __disposed = true;
    }

    private String __source;
    private JsonData __root;
    private Boolean __disposed;
}

////////// ////////// ////////// ////////// //////////

// The tree of a text.
internal static class JsonTree
{
    // The value that the tokenizer is on, to its end.
    public static JsonData ReadValue(JsonTokenizer t) => ReadValueFrom(t);

    public static JsonData ReadValueFrom(JsonTokenizer t)
    {
        JsonData first = __Make(t);

        if (t.Type != JsonTokenType.StartObject && t.Type != JsonTokenType.StartArray)
            return first;

        // The containers that are open: the node, and the name that the next value has.
        List<JsonData> open = new List<JsonData>();
        List<String> names = new List<String>();
        open.Add(first);
        names.Add("");

        while (open.Count > 0)
        {
            if (!t.Read())
                throw t.MakeError("Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed.", t.Position);

            JsonData top = open[open.Count - 1];

            switch (t.Type)
            {
                case JsonTokenType.PropertyName:
                    names[names.Count - 1] = t.Value;
                    break;

                case JsonTokenType.EndObject:
                case JsonTokenType.EndArray:
                    top.End = t.End;
                    open.RemoveAt(open.Count - 1);
                    names.RemoveAt(names.Count - 1);
                    break;

                case JsonTokenType.Comment:
                    break;

                default:
                {
                    JsonData item = __Make(t);

                    if (top.Kind == JsonValueKind.Object)
                        top.Names.Add(names[names.Count - 1]);

                    top.Items.Add(item);

                    if (t.Type == JsonTokenType.StartObject || t.Type == JsonTokenType.StartArray)
                    {
                        open.Add(item);
                        names.Add("");
                    }

                    break;
                }
            }
        }

        return first;
    }

    // The node of the token that the tokenizer is on.
    private static JsonData __Make(JsonTokenizer t)
    {
        JsonData d = new JsonData();
        d.Start = t.Start;
        d.End = t.End;
        d.Source = t.Text;

        switch (t.Type)
        {
            case JsonTokenType.StartObject:
                d.Kind = JsonValueKind.Object;
                d.Items = new List<JsonData>();
                d.Names = new List<String>();
                break;

            case JsonTokenType.StartArray:
                d.Kind = JsonValueKind.Array;
                d.Items = new List<JsonData>();
                break;

            case JsonTokenType.String:
                d.Kind = JsonValueKind.String;
                d.Text = t.Value;
                break;

            case JsonTokenType.Number:
                d.Kind = JsonValueKind.Number;
                d.Text = t.Value;
                break;

            case JsonTokenType.True:
                d.Kind = JsonValueKind.True;
                break;

            case JsonTokenType.False:
                d.Kind = JsonValueKind.False;
                break;

            case JsonTokenType.Null:
                d.Kind = JsonValueKind.Null;
                break;

            default:
                throw t.MakeError("'" + t.Type + "' is not the start of a value.", t.Start);
        }

        return d;
    }
}

////////// ////////// ////////// ////////// //////////

public struct JsonElement
{
    internal JsonElement(JsonData data)
    {
        __d = data;
    }

    private JsonData Data
    {
        get
        {
            if (__d == null)
                throw new InvalidOperationException("The JsonElement is not a value: it is the default one.");

            return __d;
        }
    }

    public JsonValueKind ValueKind => __d == null ? JsonValueKind.Undefined : __d.Kind;

    private InvalidOperationException __Wrong(String what)
    {
        return new InvalidOperationException("The requested operation requires an element of type '" + what + "', but the target element has type '" + ValueKind + "'.");
    }

    // ---- Arrays and objects

    public Int32 GetArrayLength()
    {
        if (Data.Kind != JsonValueKind.Array)
            throw __Wrong("Array");

        return __d.Items.Count;
    }

    public JsonElement this[Int32 index]
    {
        get
        {
            if (Data.Kind != JsonValueKind.Array)
                throw __Wrong("Array");

            if (index < 0 || index >= __d.Items.Count)
                throw new OutOfRangeException();

            return new JsonElement(__d.Items[index]);
        }
    }

    public JsonArrayEnumerator EnumerateArray()
    {
        if (Data.Kind != JsonValueKind.Array)
            throw __Wrong("Array");

        return new JsonArrayEnumerator(__d);
    }

    public JsonObjectEnumerator EnumerateObject()
    {
        if (Data.Kind != JsonValueKind.Object)
            throw __Wrong("Object");

        return new JsonObjectEnumerator(__d);
    }

    // The value of the property of the name (the last one, when the object has it twice).
    public Boolean TryGetProperty(String propertyName, out JsonElement value)
    {
        if (Data.Kind != JsonValueKind.Object)
            throw __Wrong("Object");

        for (Int32 k = __d.Names.Count - 1; k >= 0; k--)
        {
            if (__d.Names[k] == propertyName)
            {
                value = new JsonElement(__d.Items[k]);
                return true;
            }
        }

        value = default(JsonElement);
        return false;
    }

    public JsonElement GetProperty(String propertyName)
    {
        JsonElement value;

        if (!TryGetProperty(propertyName, out value))
            throw new KeyNotFoundException("The property '" + propertyName + "' was not found.");

        return value;
    }

    // ---- Values

    public String? GetString()
    {
        if (Data.Kind == JsonValueKind.Null)
            return null;

        if (__d.Kind != JsonValueKind.String)
            throw __Wrong("String");

        return __d.Text;
    }

    public Boolean GetBoolean()
    {
        if (Data.Kind == JsonValueKind.True)
            return true;

        if (__d.Kind == JsonValueKind.False)
            return false;

        throw __Wrong("True or False");
    }

    private String __Number()
    {
        if (Data.Kind != JsonValueKind.Number)
            throw __Wrong("Number");

        return __d.Text;
    }

    public Boolean TryGetInt32(out Int32 value) => Int32.TryParse(__Number(), out value);

    public Boolean TryGetInt64(out Int64 value) => Int64.TryParse(__Number(), out value);

    public Boolean TryGetUInt32(out UInt32 value) => UInt32.TryParse(__Number(), out value);

    public Boolean TryGetUInt64(out UInt64 value) => UInt64.TryParse(__Number(), out value);

    public Boolean TryGetInt16(out Int16 value) => Int16.TryParse(__Number(), out value);

    public Boolean TryGetUInt16(out UInt16 value) => UInt16.TryParse(__Number(), out value);

    public Boolean TryGetByte(out UInt8 value) => UInt8.TryParse(__Number(), out value);

    public Boolean TryGetSByte(out Int8 value) => Int8.TryParse(__Number(), out value);

    public Boolean TryGetDecimal(out Decimal value) => Decimal.TryParse(__Number(), out value);

    public Boolean TryGetDouble(out Double value)
    {
        Boolean ok = Double.TryParse(__Number(), out value);
        return ok && !Double.IsInfinity(value);
    }

    public Boolean TryGetSingle(out Single value)
    {
        Boolean ok = Single.TryParse(__Number(), out value);
        return ok && !Single.IsInfinity(value);
    }

    public Int32 GetInt32()
    {
        Int32 v;

        if (!TryGetInt32(out v))
            throw new FormatException("The JSON value is not in a supported Int32 format.");

        return v;
    }

    public Int64 GetInt64()
    {
        Int64 v;

        if (!TryGetInt64(out v))
            throw new FormatException("The JSON value is not in a supported Int64 format.");

        return v;
    }

    public UInt32 GetUInt32()
    {
        UInt32 v;

        if (!TryGetUInt32(out v))
            throw new FormatException("The JSON value is not in a supported UInt32 format.");

        return v;
    }

    public UInt64 GetUInt64()
    {
        UInt64 v;

        if (!TryGetUInt64(out v))
            throw new FormatException("The JSON value is not in a supported UInt64 format.");

        return v;
    }

    public Int16 GetInt16()
    {
        Int16 v;

        if (!TryGetInt16(out v))
            throw new FormatException("The JSON value is not in a supported Int16 format.");

        return v;
    }

    public UInt16 GetUInt16()
    {
        UInt16 v;

        if (!TryGetUInt16(out v))
            throw new FormatException("The JSON value is not in a supported UInt16 format.");

        return v;
    }

    public UInt8 GetByte()
    {
        UInt8 v;

        if (!TryGetByte(out v))
            throw new FormatException("The JSON value is not in a supported Byte format.");

        return v;
    }

    public Int8 GetSByte()
    {
        Int8 v;

        if (!TryGetSByte(out v))
            throw new FormatException("The JSON value is not in a supported SByte format.");

        return v;
    }

    public Double GetDouble()
    {
        Double v;

        if (!TryGetDouble(out v))
            throw new FormatException("The JSON value is not in a supported Double format.");

        return v;
    }

    public Single GetSingle()
    {
        Single v;

        if (!TryGetSingle(out v))
            throw new FormatException("The JSON value is not in a supported Single format.");

        return v;
    }

    public Decimal GetDecimal()
    {
        Decimal v;

        if (!TryGetDecimal(out v))
            throw new FormatException("The JSON value is not in a supported Decimal format.");

        return v;
    }

    public Boolean TryGetDateTime(out DateTime value)
    {
        if (Data.Kind != JsonValueKind.String)
            throw __Wrong("String");

        return JsonDates.TryParse(__d.Text, out value);
    }

    public DateTime GetDateTime()
    {
        DateTime v;

        if (!TryGetDateTime(out v))
            throw new FormatException("The JSON value is not in a supported DateTime format.");

        return v;
    }

    public Boolean TryGetGuid(out Guid value)
    {
        if (Data.Kind != JsonValueKind.String)
            throw __Wrong("String");

        return Guid.TryParse(__d.Text, out value);
    }

    public Guid GetGuid()
    {
        Guid v;

        if (!TryGetGuid(out v))
            throw new FormatException("The JSON value is not in a supported Guid format.");

        return v;
    }

    public UInt8[] GetBytesFromBase64()
    {
        if (Data.Kind != JsonValueKind.String)
            throw __Wrong("String");

        try
        {
            return Convert.FromBase64String(__d.Text);
        }
        catch (FormatException)
        {
            throw new FormatException("The JSON value is not in a supported base 64 format.");
        }
    }

    // Whether the string (or the name) is the text.
    public Boolean ValueEquals(String? text)
    {
        if (Data.Kind == JsonValueKind.Null)
            return text == null;

        if (__d.Kind != JsonValueKind.String)
            throw __Wrong("String");

        return text != null && __d.Text == text;
    }

    // ---- The text

    // The text of the value as the document has it (the escapes are not decoded).
    public String GetRawText()
    {
        JsonData d = Data;
        return d.Source.Substring(d.Start, d.End - d.Start);
    }

    // A string is its characters, a number or an object its text, true and false are True and False (as in .NET), null is "".
    public String ToString()
    {
        switch (ValueKind)
        {
            case JsonValueKind.String:
                return __d.Text;

            case JsonValueKind.True:
                return "True";

            case JsonValueKind.False:
                return "False";

            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return "";

            default:
                return GetRawText();
        }
    }

    public Void WriteTo(Utf8JsonWriter writer)
    {
        if (writer == null)
            throw new ArgumentException("writer");

        JsonWriting.Write(Data, writer);
    }

    // The same element: the document does not change.
    public JsonElement Clone() => this;

    private JsonData? __d;
}

////////// ////////// ////////// ////////// //////////

// A property of an object.
public struct JsonProperty
{
    internal JsonProperty(String name, JsonData value)
    {
        __name = name;
        __value = value;
    }

    public String Name => __name;

    public JsonElement Value => new JsonElement(__value);

    public Boolean NameEquals(String? text) => text != null && __name == text;

    public Void WriteTo(Utf8JsonWriter writer)
    {
        writer.WritePropertyName(__name);
        Value.WriteTo(writer);
    }

    public String ToString() => Value.GetRawText().Length >= 0 ? "\"" + __name + "\": " + Value.GetRawText() : "";

    private String __name;
    private JsonData __value;
}

////////// ////////// ////////// ////////// //////////

public class JsonArrayEnumerator : IEnumerable<JsonElement>, IEnumerator<JsonElement>
{
    internal JsonArrayEnumerator(JsonData array)
    {
        __array = array;
        __index = -1;
    }

    public JsonElement Current => new JsonElement(__array.Items[__index]);

    public Boolean MoveNext()
    {
        if (__index + 1 >= __array.Items.Count)
            return false;

        __index++;
        return true;
    }

    public Void Reset()
    {
        __index = -1;
    }

    public Void Dispose() { }

    public IEnumerator<JsonElement> GetEnumerator() => new JsonArrayEnumerator(__array);

    private JsonData __array;
    private Int32 __index;
}

public class JsonObjectEnumerator : IEnumerable<JsonProperty>, IEnumerator<JsonProperty>
{
    internal JsonObjectEnumerator(JsonData obj)
    {
        __obj = obj;
        __index = -1;
    }

    public JsonProperty Current => new JsonProperty(__obj.Names[__index], __obj.Items[__index]);

    public Boolean MoveNext()
    {
        if (__index + 1 >= __obj.Items.Count)
            return false;

        __index++;
        return true;
    }

    public Void Reset()
    {
        __index = -1;
    }

    public Void Dispose() { }

    public IEnumerator<JsonProperty> GetEnumerator() => new JsonObjectEnumerator(__obj);

    private JsonData __obj;
    private Int32 __index;
}

////////// ////////// ////////// ////////// //////////

// A node written to a writer.
internal static class JsonWriting
{
    public static Void Write(JsonData d, Utf8JsonWriter w)
    {
        switch (d.Kind)
        {
            case JsonValueKind.Object:
                w.WriteStartObject();

                for (Int32 k = 0; k < d.Items.Count; k++)
                {
                    w.WritePropertyName(d.Names[k]);
                    Write(d.Items[k], w);
                }

                w.WriteEndObject();
                break;

            case JsonValueKind.Array:
                w.WriteStartArray();

                for (Int32 k = 0; k < d.Items.Count; k++)
                    Write(d.Items[k], w);

                w.WriteEndArray();
                break;

            case JsonValueKind.String:
                w.WriteStringValue(d.Text);
                break;

            case JsonValueKind.Number:
                w.WriteRawValue(d.Text, true);
                break;

            case JsonValueKind.True:
                w.WriteBooleanValue(true);
                break;

            case JsonValueKind.False:
                w.WriteBooleanValue(false);
                break;

            default:
                w.WriteNullValue();
                break;
        }
    }
}
