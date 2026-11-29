/*
 *  System.dll
 *
 *  Utf8JsonReader: reads the tokens of a JSON text, one after the other, and the values of the tokens. The bytes are decoded when the reader is
 *  made (a byte order mark is skipped); the positions are those of the characters.
 */

namespace Text.Json;

////////// ////////// ////////// ////////// //////////

public class Utf8JsonReader
{
    public Utf8JsonReader(UInt8[] jsonData) : this(jsonData, null) { }

    public Utf8JsonReader(UInt8[] jsonData, JsonReaderOptions? options)
    {
        if (jsonData == null)
            throw new ArgumentException("jsonData");

        __tokenizer = new JsonTokenizer(Encoding.UTF8.GetString(jsonData), options);
    }

    // The reader of a text (not in .NET: it has the bytes).
    public Utf8JsonReader(String json) : this(json, null) { }

    public Utf8JsonReader(String json, JsonReaderOptions? options)
    {
        if (json == null)
            throw new ArgumentException("json");

        __tokenizer = new JsonTokenizer(json, options);
    }

    public JsonTokenType TokenType => __tokenizer.Type;

    // The depth of the token: the one of the array or the object that has it (the start and the end of one have the same depth).
    public Int32 CurrentDepth => __tokenizer.Depth;

    // The place of the token in the bytes of the UTF-8 (of a string: its first quotation mark).
    public Int64 TokenStartIndex => __Bytes(__tokenizer.Start);

    // What was read so far, in bytes.
    public Int64 BytesConsumed => __Bytes(__tokenizer.Position);

    private Int64 __Bytes(Int32 chars)
    {
        return Encoding.UTF8.GetByteCount(__tokenizer.Text.Substring(0, chars));
    }

    public Boolean IsFinalBlock => true;

    public Boolean HasValueSequence => false;

    public JsonReaderOptions Options => __tokenizer.Options;

    // Whether the string of the token has escapes (\n, A).
    public Boolean ValueIsEscaped => __tokenizer.HasEscapes;

    // Reads the next token; false at the end.
    public Boolean Read() => __tokenizer.Read();

    // The text of the token: the characters between the quotation marks, as they are written.
    public String ValueText
    {
        get
        {
            JsonTokenType t = __tokenizer.Type;

            if (t == JsonTokenType.String || t == JsonTokenType.PropertyName)
                return __tokenizer.Text.Substring(__tokenizer.Start + 1, __tokenizer.End - __tokenizer.Start - 2);

            return __tokenizer.Value;
        }
    }

    // ---- Skipping

    // Reads the token and what is in it, if it is a start: the reader is on its end.
    public Void Skip()
    {
        if (__tokenizer.Type == JsonTokenType.PropertyName)
            Read();

        if (__tokenizer.Type == JsonTokenType.StartObject || __tokenizer.Type == JsonTokenType.StartArray)
        {
            Int32 depth = __tokenizer.Depth;

            while (Read())
            {
                if (__tokenizer.Depth == depth && (__tokenizer.Type == JsonTokenType.EndObject || __tokenizer.Type == JsonTokenType.EndArray))
                    return;
            }
        }
    }

    public Boolean TrySkip()
    {
        Skip();
        return true;
    }

    // ---- The values

    private InvalidOperationException __Wrong(String what)
    {
        return new InvalidOperationException("Cannot get the value of a token type '" + __tokenizer.Type + "' as " + what + ".");
    }

    // The string of a string token, the name of a name token; null for null.
    public String? GetString()
    {
        JsonTokenType t = __tokenizer.Type;

        if (t == JsonTokenType.Null)
            return null;

        if (t != JsonTokenType.String && t != JsonTokenType.PropertyName)
            throw __Wrong("a string");

        return __tokenizer.Value;
    }

    public String GetComment()
    {
        if (__tokenizer.Type != JsonTokenType.Comment)
            throw __Wrong("a comment");

        return __tokenizer.Value;
    }

    public Boolean GetBoolean()
    {
        if (__tokenizer.Type == JsonTokenType.True)
            return true;

        if (__tokenizer.Type == JsonTokenType.False)
            return false;

        throw __Wrong("a Boolean");
    }

    // Whether the string (the value or the name) is the text, compared with the escapes decoded.
    public Boolean ValueTextEquals(String text)
    {
        JsonTokenType t = __tokenizer.Type;

        if (t != JsonTokenType.String && t != JsonTokenType.PropertyName)
            throw __Wrong("a string");

        return __tokenizer.Value == text;
    }

    private String __Number()
    {
        if (__tokenizer.Type != JsonTokenType.Number)
            throw __Wrong("a number");

        return __tokenizer.Value;
    }

    public Boolean TryGetInt32(out Int32 value) => Int32.TryParse(__Number(), out value);

    public Boolean TryGetInt64(out Int64 value) => Int64.TryParse(__Number(), out value);

    public Boolean TryGetUInt32(out UInt32 value) => UInt32.TryParse(__Number(), out value);

    public Boolean TryGetUInt64(out UInt64 value) => UInt64.TryParse(__Number(), out value);

    public Boolean TryGetInt16(out Int16 value) => Int16.TryParse(__Number(), out value);

    public Boolean TryGetUInt16(out UInt16 value) => UInt16.TryParse(__Number(), out value);

    public Boolean TryGetByte(out UInt8 value) => UInt8.TryParse(__Number(), out value);

    public Boolean TryGetSByte(out Int8 value) => Int8.TryParse(__Number(), out value);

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

    public Boolean TryGetDecimal(out Decimal value) => Decimal.TryParse(__Number(), out value);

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

    // The string as a date (ISO 8601) and a GUID.
    public Boolean TryGetDateTime(out DateTime value)
    {
        value = default(DateTime);

        if (__tokenizer.Type != JsonTokenType.String)
            throw __Wrong("a date");

        return JsonDates.TryParse(__tokenizer.Value, out value);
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
        value = default(Guid);

        if (__tokenizer.Type != JsonTokenType.String)
            throw __Wrong("a GUID");

        return Guid.TryParse(__tokenizer.Value, out value);
    }

    public Guid GetGuid()
    {
        Guid v;

        if (!TryGetGuid(out v))
            throw new FormatException("The JSON value is not in a supported Guid format.");

        return v;
    }

    // The bytes of a string that is base 64.
    public Boolean TryGetBytesFromBase64(out UInt8[]? value)
    {
        value = null;

        if (__tokenizer.Type != JsonTokenType.String)
            throw __Wrong("bytes");

        try
        {
            value = Convert.FromBase64String(__tokenizer.Value);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public UInt8[] GetBytesFromBase64()
    {
        UInt8[]? v;

        if (!TryGetBytesFromBase64(out v))
            throw new FormatException("The JSON value is not in a supported base 64 format.");

        return v;
    }

    internal JsonTokenizer Tokenizer => __tokenizer;

    private JsonTokenizer __tokenizer;
}
