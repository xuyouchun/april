/*
 *  System.dll
 *
 *  The options of the serializer, its attributes (System.Text.Json.Serialization) and the converters of the user.
 */

namespace Text.Json;

using Collections;
using Reflection;
using Text.Encodings.Web;

////////// ////////// ////////// ////////// //////////

// When a property is not written.
public enum JsonIgnoreCondition
{
    Never = 0,
    Always = 1,
    WhenWritingDefault = 2,
    WhenWritingNull = 3
}

// How the numbers are read and written: as numbers (the default), or as strings.
public enum JsonNumberHandling
{
    Strict = 0,
    AllowReadingFromString = 1,
    WriteAsString = 2,
    AllowNamedFloatingPointLiterals = 4
}

////////// ////////// ////////// ////////// //////////

public class JsonSerializerOptions
{
    public JsonSerializerOptions() { }

    public static JsonSerializerOptions Default => new JsonSerializerOptions();

    // Copies the options (the converters are shared).
    public JsonSerializerOptions(JsonSerializerOptions options)
    {
        WriteIndented = options.WriteIndented;
        PropertyNamingPolicy = options.PropertyNamingPolicy;
        DictionaryKeyPolicy = options.DictionaryKeyPolicy;
        PropertyNameCaseInsensitive = options.PropertyNameCaseInsensitive;
        IncludeFields = options.IncludeFields;
        DefaultIgnoreCondition = options.DefaultIgnoreCondition;
        IgnoreReadOnlyProperties = options.IgnoreReadOnlyProperties;
        IgnoreNullValues = options.IgnoreNullValues;
        AllowTrailingCommas = options.AllowTrailingCommas;
        ReadCommentHandling = options.ReadCommentHandling;
        MaxDepth = options.MaxDepth;
        NumberHandling = options.NumberHandling;
        Encoder = options.Encoder;
        IndentCharacter = options.IndentCharacter;
        IndentSize = options.IndentSize;
        NewLine = options.NewLine;
        ReferenceHandler = options.ReferenceHandler;

        for (Int32 k = 0; k < options.Converters.Count; k++)
            Converters.Add(options.Converters[k]);
    }

    private List<JsonConverter> __converters = new List<JsonConverter>();

    // The converters of the user, the first that can convert the type is the one.
    public List<JsonConverter> Converters => __converters;

    public Boolean WriteIndented { get; set; }

    public Char IndentCharacter { get; set; } = ' ';

    public Int32 IndentSize { get; set; } = 2;

    public String NewLine { get; set; } = "\n";

    // The names of the properties that are written (and read): null is the names as they are.
    public JsonNamingPolicy? PropertyNamingPolicy { get; set; }

    // The names of the keys of the dictionaries.
    public JsonNamingPolicy? DictionaryKeyPolicy { get; set; }

    public Boolean PropertyNameCaseInsensitive { get; set; }

    // The public fields are properties of the object too.
    public Boolean IncludeFields { get; set; }

    public JsonIgnoreCondition DefaultIgnoreCondition { get; set; }

    // The properties that have no setter are not written.
    public Boolean IgnoreReadOnlyProperties { get; set; }

    // The same as DefaultIgnoreCondition = WhenWritingNull.
    public Boolean IgnoreNullValues { get; set; }

    public Boolean AllowTrailingCommas { get; set; }

    public JsonCommentHandling ReadCommentHandling { get; set; }

    public Int32 MaxDepth { get; set; }

    public JsonNumberHandling NumberHandling { get; set; }

    public JavaScriptEncoder? Encoder { get; set; }

    // What is done with an object that is reached again: ReferenceHandler.Preserve ($id and $ref), ReferenceHandler.IgnoreCycles (null for a cycle). The
    // default is none: a cycle ends with a JsonException when the depth is over MaxDepth.
    public ReferenceHandler? ReferenceHandler { get; set; }

    // What a serialization that has a ReferenceHandler knows of the objects it met: it is made when the serialization starts, on a copy of the options.
    internal JsonReferenceState? State;

    internal JsonSerializerOptions WithState()
    {
        JsonSerializerOptions copy = new JsonSerializerOptions(this);
        copy.State = new JsonReferenceState();
        return copy;
    }

    internal Int32 Depth => MaxDepth == 0 ? 64 : MaxDepth;

    internal Boolean Has(JsonNumberHandling flag) => ((Int32)NumberHandling & (Int32)flag) != 0;

    internal JsonIgnoreCondition IgnoreCondition => IgnoreNullValues && DefaultIgnoreCondition == JsonIgnoreCondition.Never
        ? JsonIgnoreCondition.WhenWritingNull : DefaultIgnoreCondition;

    internal JsonWriterOptions ToWriterOptions()
    {
        JsonWriterOptions o = new JsonWriterOptions();
        o.Indented = WriteIndented;
        o.Encoder = Encoder;
        o.IndentCharacter = IndentCharacter;
        o.IndentSize = IndentSize;
        o.NewLine = NewLine;
        o.MaxDepth = Depth;
        return o;
    }

    internal JsonDocumentOptions ToDocumentOptions()
    {
        JsonDocumentOptions o = new JsonDocumentOptions();
        o.AllowTrailingCommas = AllowTrailingCommas;
        o.CommentHandling = ReadCommentHandling == JsonCommentHandling.Allow ? JsonCommentHandling.Skip : ReadCommentHandling;
        o.MaxDepth = Depth;
        return o;
    }
}

////////// ////////// ////////// ////////// //////////

// The name that a property has in the JSON.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class JsonPropertyNameAttribute : Attribute
{
    public JsonPropertyNameAttribute(String name)
    {
        Name = name;
    }

    public String Name { get; set; }
}

// The property is not written and not read.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class JsonIgnoreAttribute : Attribute
{
    public JsonIgnoreAttribute() { }

    public JsonIgnoreCondition Condition { get; set; }
}

// A field or a property that is not public is a property of the JSON.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class JsonIncludeAttribute : Attribute
{
    public JsonIncludeAttribute() { }
}

// The place of a property among the others (the smaller first, the default is 0).
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class JsonPropertyOrderAttribute : Attribute
{
    public JsonPropertyOrderAttribute(Int32 order)
    {
        Order = order;
    }

    public Int32 Order { get; set; }
}

// The converter of a type or of a property: the type of a class that derives from JsonConverter, that has a constructor without params.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Interface | AttributeTargets.Property | AttributeTargets.Field)]
public class JsonConverterAttribute : Attribute
{
    public JsonConverterAttribute(Type converterType)
    {
        ConverterType = converterType;
    }

    public Type ConverterType { get; set; }
}

////////// ////////// ////////// ////////// //////////

// A converter of the user: it says the types that it converts, and reads and writes the values of them.
public abstract class JsonConverter
{
    internal JsonConverter() { }

    public abstract Boolean CanConvert(Type typeToConvert);

    // The converter reads the value of the token that the reader is on and leaves the reader on the last token of it.
    internal abstract Object? ReadObject(Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);

    internal abstract Void WriteObject(Utf8JsonWriter writer, Object? value, JsonSerializerOptions options);
}

public abstract class JsonConverter<T> : JsonConverter
{
    protected JsonConverter() { }

    public override Boolean CanConvert(Type typeToConvert) => typeToConvert.Equals(typeof(T));

    public abstract T Read(Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);

    public abstract Void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options);

    internal override Object? ReadObject(Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return (Object?)Read(reader, typeToConvert, options);
    }

    internal override Void WriteObject(Utf8JsonWriter writer, Object? value, JsonSerializerOptions options)
    {
        Write(writer, (T)value, options);
    }
}

// The enums as their names ("Red"), not as their numbers.
public class JsonStringEnumConverter : JsonConverter
{
    public JsonStringEnumConverter() { }

    public override Boolean CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    internal override Object? ReadObject(Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return JsonValues.EnumFromNumber(typeToConvert, reader.GetInt64());

        String name = reader.GetString();
        Object? value = JsonValues.EnumFromName(typeToConvert, name);

        if (value == null)
            throw new JsonException("The JSON value '" + name + "' could not be converted to " + typeToConvert.NameInAssembly + ".");

        return value;
    }

    internal override Void WriteObject(Utf8JsonWriter writer, Object? value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(JsonValues.EnumName(value));
    }
}
