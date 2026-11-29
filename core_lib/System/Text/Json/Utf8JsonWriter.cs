/*
 *  System.dll
 *
 *  Utf8JsonWriter: writes the tokens of a JSON text, and checks that the document is well formed (a value of an object has a name, the arrays and
 *  the objects are ended in order, there is one value at the top). What is written is kept until Flush: then it is bytes (UTF-8) of the stream, or the
 *  text of the writer of text.
 */

namespace Text.Json;

using Collections;
using IO;
using Text.Encodings.Web;

////////// ////////// ////////// ////////// //////////

public class Utf8JsonWriter : IDisposable
{
    public Utf8JsonWriter(Stream utf8Json) : this(utf8Json, null) { }

    public Utf8JsonWriter(Stream utf8Json, JsonWriterOptions? options)
    {
        if (utf8Json == null)
            throw new ArgumentException("utf8Json");

        __stream = utf8Json;
        __Init(options);
    }

    // The writer of a text (not in .NET: it has the bytes).
    public Utf8JsonWriter(TextWriter textWriter) : this(textWriter, null) { }

    public Utf8JsonWriter(TextWriter textWriter, JsonWriterOptions? options)
    {
        if (textWriter == null)
            throw new ArgumentException("textWriter");

        __text = textWriter;
        __Init(options);
    }

    private Void __Init(JsonWriterOptions? options)
    {
        __options = options == null ? new JsonWriterOptions() : options.Clone();
        __encoder = __options.Encoder == null ? JavaScriptEncoder.Default : __options.Encoder;
        __sb = new StringBuilder();
        __stack = new List<Boolean>();
        __first = true;
    }

    public JsonWriterOptions Options => __options;

    // The depth of the array or the object that is open.
    public Int32 CurrentDepth => __stack.Count;

    // What is written and not flushed, and what was flushed (in bytes of the UTF-8).
    public Int64 BytesPending => Encoding.UTF8.GetByteCount(__sb.ToString());

    public Int64 BytesCommitted => __committed;

    // ---- Objects and arrays

    public Void WriteStartObject()
    {
        __BeforeValue();
        __sb.Append('{');
        __Open(true);
    }

    public Void WriteStartObject(String propertyName)
    {
        WritePropertyName(propertyName);
        WriteStartObject();
    }

    public Void WriteStartArray()
    {
        __BeforeValue();
        __sb.Append('[');
        __Open(false);
    }

    public Void WriteStartArray(String propertyName)
    {
        WritePropertyName(propertyName);
        WriteStartArray();
    }

    public Void WriteEndObject() => __Close(true);

    public Void WriteEndArray() => __Close(false);

    private Void __Open(Boolean isObject)
    {
        if (__stack.Count >= __options.Depth)
            throw new InvalidOperationException("The JSON writer cannot go deeper than the maximum depth of " + __options.Depth + ".");

        __stack.Add(isObject);
        __first = true;
        __afterName = false;
    }

    private Void __Close(Boolean isObject)
    {
        if (!__options.SkipValidation)
        {
            if (__stack.Count == 0 || __stack[__stack.Count - 1] != isObject)
                throw new InvalidOperationException("Cannot write the end of " + (isObject ? "an object" : "an array") + ": " + (__stack.Count == 0 ? "there is none open" : "the one that is open is " + (isObject ? "an array" : "an object")) + ".");

            if (__afterName)
                throw new InvalidOperationException("Cannot write the end of an object: a property name has no value.");
        }

        if (__stack.Count > 0)
            __stack.RemoveAt(__stack.Count - 1);

        if (!__first && __options.Indented)
            __NewLine(__stack.Count);

        __sb.Append(isObject ? '}' : ']');
        __first = false;
        __afterName = false;
    }

    // ---- Property names

    public Void WritePropertyName(String propertyName)
    {
        if (propertyName == null)
            throw new ArgumentException("propertyName");

        if (!__options.SkipValidation)
        {
            if (__stack.Count == 0 || !__stack[__stack.Count - 1])
                throw new InvalidOperationException("Cannot write a property name: it needs an object.");

            if (__afterName)
                throw new InvalidOperationException("Cannot write a property name after a property name: the value is missing.");
        }

        if (!__first)
            __sb.Append(',');

        if (__options.Indented)
            __NewLine(__stack.Count);

        __Quote(propertyName);
        __sb.Append(__options.Indented ? ": " : ":");
        __first = false;
        __afterName = true;
    }

    // ---- The values

    // Before a value: the comma, the line, the check that the value is where one is expected.
    private Void __BeforeValue()
    {
        if (__stack.Count == 0)
        {
            if (__topDone && !__options.SkipValidation)
                throw new InvalidOperationException("Cannot write more than one value at the top: the document has its value.");

            __topDone = true;
            return;
        }

        Boolean inObject = __stack[__stack.Count - 1];

        if (inObject && !__afterName && !__options.SkipValidation)
            throw new InvalidOperationException("Cannot write a value in an object without a property name.");

        if (!inObject || !__afterName)
        {
            if (!__first)
                __sb.Append(',');

            if (__options.Indented)
                __NewLine(__stack.Count);
        }

        __first = false;
        __afterName = false;
    }

    public Void WriteStringValue(String? value)
    {
        if (value == null)
        {
            WriteNullValue();
            return;
        }

        __BeforeValue();
        __Quote(value);
    }

    public Void WriteStringValue(DateTime value)
    {
        __BeforeValue();
        __sb.Append('"').Append(JsonDates.Format(value)).Append('"');
    }

    public Void WriteStringValue(Guid value)
    {
        __BeforeValue();
        __sb.Append('"').Append(value.ToString()).Append('"');
    }

    public Void WriteNumberValue(Int32 value)
    {
        __BeforeValue();
        __sb.Append(value.ToString());
    }

    public Void WriteNumberValue(UInt32 value)
    {
        __BeforeValue();
        __sb.Append(value.ToString());
    }

    public Void WriteNumberValue(Int64 value)
    {
        __BeforeValue();
        __sb.Append(value.ToString());
    }

    public Void WriteNumberValue(UInt64 value)
    {
        __BeforeValue();
        __sb.Append(value.ToString());
    }

    public Void WriteNumberValue(Decimal value)
    {
        __BeforeValue();
        __sb.Append(value.ToString());
    }

    public Void WriteNumberValue(Double value)
    {
        if (Double.IsNaN(value) || Double.IsInfinity(value))
            throw new ArgumentException("Writing " + value + " is not valid JSON: a number is finite.");

        __BeforeValue();
        __sb.Append(value.ToString());
    }

    public Void WriteNumberValue(Single value)
    {
        if (Single.IsNaN(value) || Single.IsInfinity(value))
            throw new ArgumentException("Writing " + value + " is not valid JSON: a number is finite.");

        __BeforeValue();
        __sb.Append(value.ToString());
    }

    public Void WriteBooleanValue(Boolean value)
    {
        __BeforeValue();
        __sb.Append(value ? "true" : "false");
    }

    public Void WriteNullValue()
    {
        __BeforeValue();
        __sb.Append("null");
    }

    public Void WriteBase64StringValue(UInt8[] bytes)
    {
        __BeforeValue();
        __sb.Append('"').Append(Convert.ToBase64String(bytes)).Append('"');
    }

    // The text as it is: it is a JSON value (it is checked, unless skipInputValidation).
    public Void WriteRawValue(String json) => WriteRawValue(json, false);

    public Void WriteRawValue(String json, Boolean skipInputValidation)
    {
        if (json == null)
            throw new ArgumentException("json");

        if (!skipInputValidation)
            __CheckRaw(json);

        __BeforeValue();
        __sb.Append(json);
    }

    // The text is one JSON value.
    private static Void __CheckRaw(String json)
    {
        try
        {
            JsonTokenizer check = new JsonTokenizer(json, null);

            if (!check.Read())
                throw new ArgumentException("The raw JSON is empty.");

            if (check.Type == JsonTokenType.StartObject || check.Type == JsonTokenType.StartArray)
            {
                Int32 depth = check.Depth;

                while (check.Read() && !((check.Type == JsonTokenType.EndObject || check.Type == JsonTokenType.EndArray) && check.Depth == depth))
                {
                }
            }

            if (check.Read())
                throw new ArgumentException("The raw JSON has more than one value.");
        }
        catch (JsonException e)
        {
            throw new ArgumentException("The raw JSON is not valid: " + e.Message);
        }
    }

    public Void WriteCommentValue(String value)
    {
        if (value == null)
            throw new ArgumentException("value");

        if (value.IndexOf("*/") >= 0)
            throw new ArgumentException("The comment cannot contain '*/'.");

        // A comment is not a value: it has the line of one, and not the comma (the next value has it: [1/*c*/,2]).
        if (__stack.Count > 0 && !__afterName && __options.Indented)
            __NewLine(__stack.Count);

        __sb.Append("/*").Append(value).Append("*/");
    }

    // ---- Name and value together

    public Void WriteString(String propertyName, String? value)
    {
        WritePropertyName(propertyName);
        WriteStringValue(value);
    }

    public Void WriteString(String propertyName, DateTime value)
    {
        WritePropertyName(propertyName);
        WriteStringValue(value);
    }

    public Void WriteString(String propertyName, Guid value)
    {
        WritePropertyName(propertyName);
        WriteStringValue(value);
    }

    public Void WriteNumber(String propertyName, Int32 value)
    {
        WritePropertyName(propertyName);
        WriteNumberValue(value);
    }

    public Void WriteNumber(String propertyName, UInt32 value)
    {
        WritePropertyName(propertyName);
        WriteNumberValue(value);
    }

    public Void WriteNumber(String propertyName, Int64 value)
    {
        WritePropertyName(propertyName);
        WriteNumberValue(value);
    }

    public Void WriteNumber(String propertyName, UInt64 value)
    {
        WritePropertyName(propertyName);
        WriteNumberValue(value);
    }

    public Void WriteNumber(String propertyName, Decimal value)
    {
        WritePropertyName(propertyName);
        WriteNumberValue(value);
    }

    public Void WriteNumber(String propertyName, Double value)
    {
        WritePropertyName(propertyName);
        WriteNumberValue(value);
    }

    public Void WriteNumber(String propertyName, Single value)
    {
        WritePropertyName(propertyName);
        WriteNumberValue(value);
    }

    public Void WriteBoolean(String propertyName, Boolean value)
    {
        WritePropertyName(propertyName);
        WriteBooleanValue(value);
    }

    public Void WriteNull(String propertyName)
    {
        WritePropertyName(propertyName);
        WriteNullValue();
    }

    public Void WriteBase64String(String propertyName, UInt8[] bytes)
    {
        WritePropertyName(propertyName);
        WriteBase64StringValue(bytes);
    }

    // ---- Text

    private Void __Quote(String text)
    {
        __sb.Append('"');
        __encoder.EncodeTo(text, __sb);
        __sb.Append('"');
    }

    private Void __NewLine(Int32 depth)
    {
        __sb.Append(__options.NewLine);
        __sb.Append(__options.IndentCharacter, depth * __options.IndentSize);
    }

    // ---- Flushing

    // The text is written to the stream (as UTF-8) or the writer.
    public Void Flush()
    {
        if (__disposed)
            throw new ObjectDisposedException("Utf8JsonWriter");

        String text = __sb.ToString();
        __sb.Clear();

        if (__stream != null)
        {
            UInt8[] bytes = Encoding.UTF8.GetBytes(text);
            __stream.Write(bytes, 0, bytes.Length);
            __stream.Flush();
            __committed += bytes.Length;
        }
        else
        {
            __text.Write(text);
            __text.Flush();
            __committed += Encoding.UTF8.GetByteCount(text);
        }
    }

    // A writer for another output, with the same options: nothing of the old one is kept.
    public Void Reset()
    {
        __sb.Clear();
        __stack.Clear();
        __first = true;
        __afterName = false;
        __topDone = false;
        __committed = 0;
    }

    public Void Reset(Stream utf8Json)
    {
        __stream = utf8Json;
        __text = null;
        Reset();
    }

    public Void Reset(TextWriter textWriter)
    {
        __text = textWriter;
        __stream = null;
        Reset();
    }

    public Void Dispose()
    {
        if (__disposed)
            return;

        Flush();
        __disposed = true;
    }

    private Stream? __stream;
    private TextWriter? __text;
    private JsonWriterOptions __options;
    private JavaScriptEncoder __encoder;
    private StringBuilder __sb;

    // The containers that are open: true for an object.
    private List<Boolean> __stack;

    // Nothing is written in the container yet (no comma); a name was written and its value is expected; the top value is written.
    private Boolean __first;
    private Boolean __afterName;
    private Boolean __topDone;
    private Int64 __committed;
    private Boolean __disposed;
}
