/*
 *  System.dll
 *
 *  JsonSerializer: the objects as JSON, and the JSON as objects. It reads the types by reflection: the public properties (and the fields, when the
 *  options say so), the collections that have Add and GetEnumerator (List, HashSet ...), the dictionaries, the arrays, the enums, the numbers,
 *  the strings, the dates, the GUIDs, JsonElement and JsonNode. What the user changes: the options, the attributes, the converters.
 */

namespace Text.Json;

using Collections;
using IO;
using Reflection;
using Text.Json.Nodes;
using Threading;
using Threading.Tasks;
using Utilities;

////////// ////////// ////////// ////////// //////////

public static class JsonSerializer
{
    // ---- Writing

    public static String Serialize<TValue>(TValue value) => Serialize<TValue>(value, null);

    public static String Serialize<TValue>(TValue value, JsonSerializerOptions? options)
    {
        return JsonEngine.ToText((Object?)value, typeof(TValue), options);
    }

    public static String Serialize(Object? value, Type inputType) => JsonEngine.ToText(value, inputType, null);

    public static String Serialize(Object? value, Type inputType, JsonSerializerOptions? options) => JsonEngine.ToText(value, inputType, options);

    public static Void Serialize<TValue>(Utf8JsonWriter writer, TValue value, JsonSerializerOptions? options)
    {
        JsonEngine.Write(writer, (Object?)value, typeof(TValue), options == null ? new JsonSerializerOptions() : options);
    }

    public static Void Serialize<TValue>(Utf8JsonWriter writer, TValue value) => Serialize<TValue>(writer, value, null);

    public static Void Serialize<TValue>(Stream utf8Json, TValue value) => Serialize<TValue>(utf8Json, value, null);

    public static Void Serialize<TValue>(Stream utf8Json, TValue value, JsonSerializerOptions? options)
    {
        Utf8JsonWriter writer = new Utf8JsonWriter(utf8Json, options == null ? null : options.ToWriterOptions());
        Serialize<TValue>(writer, value, options);
        writer.Flush();
    }

    public static UInt8[] SerializeToUtf8Bytes<TValue>(TValue value) => SerializeToUtf8Bytes<TValue>(value, null);

    public static UInt8[] SerializeToUtf8Bytes<TValue>(TValue value, JsonSerializerOptions? options)
    {
        return Encoding.UTF8.GetBytes(Serialize<TValue>(value, options));
    }

    public static JsonElement SerializeToElement<TValue>(TValue value) => SerializeToElement<TValue>(value, null);

    public static JsonElement SerializeToElement<TValue>(TValue value, JsonSerializerOptions? options)
    {
        return JsonDocument.Parse(Serialize<TValue>(value, options)).RootElement;
    }

    public static JsonNode? SerializeToNode<TValue>(TValue value) => SerializeToNode<TValue>(value, null);

    public static JsonNode? SerializeToNode<TValue>(TValue value, JsonSerializerOptions? options)
    {
        return JsonNode.Parse(Serialize<TValue>(value, options));
    }

    // ---- Streams that wait

    // The JSON as UTF-8 is written to the stream (the task ends when it is written).
    public static Task SerializeAsync<TValue>(Stream utf8Json, TValue value, JsonSerializerOptions? options, CancellationToken cancellationToken)
    {
        return JsonStreams.WriteTextAsync(utf8Json, Serialize<TValue>(value, options), cancellationToken);
    }

    public static Task SerializeAsync<TValue>(Stream utf8Json, TValue value, JsonSerializerOptions? options) => SerializeAsync<TValue>(utf8Json, value, options, CancellationToken.None);

    public static Task SerializeAsync<TValue>(Stream utf8Json, TValue value) => SerializeAsync<TValue>(utf8Json, value, null, CancellationToken.None);

    // The stream is read to its end, then the value is made of it.
    public static Task<TValue> DeserializeAsync<TValue>(Stream utf8Json, JsonSerializerOptions? options, CancellationToken cancellationToken)
    {
        return JsonAsyncCompletion<TValue>.Of(JsonStreams.ReadAsync(utf8Json, typeof(TValue), options, cancellationToken));
    }

    public static Task<TValue> DeserializeAsync<TValue>(Stream utf8Json, JsonSerializerOptions? options) => DeserializeAsync<TValue>(utf8Json, options, CancellationToken.None);

    public static Task<TValue> DeserializeAsync<TValue>(Stream utf8Json) => DeserializeAsync<TValue>(utf8Json, null, CancellationToken.None);

    // The items of a JSON array, one after the other as the stream gives their text: await foreach (Item item in JsonSerializer.DeserializeAsyncEnumerable<Item>(stream))
    // makes an item as soon as its text has come (the whole array is never in the memory).
    public static IAsyncEnumerable<TValue> DeserializeAsyncEnumerable<TValue>(Stream utf8Json, JsonSerializerOptions? options, CancellationToken cancellationToken)
    {
        return new JsonAsyncEnumerable<TValue>(utf8Json, options, cancellationToken);
    }

    public static IAsyncEnumerable<TValue> DeserializeAsyncEnumerable<TValue>(Stream utf8Json, JsonSerializerOptions? options)
        => DeserializeAsyncEnumerable<TValue>(utf8Json, options, CancellationToken.None);

    public static IAsyncEnumerable<TValue> DeserializeAsyncEnumerable<TValue>(Stream utf8Json)
        => DeserializeAsyncEnumerable<TValue>(utf8Json, null, CancellationToken.None);

    // ---- Reading

    public static TValue Deserialize<TValue>(String json) => Deserialize<TValue>(json, null);

    public static TValue Deserialize<TValue>(String json, JsonSerializerOptions? options)
    {
        return (TValue)JsonEngine.FromText(json, typeof(TValue), options);
    }

    public static Object? Deserialize(String json, Type returnType) => JsonEngine.FromText(json, returnType, null);

    public static Object? Deserialize(String json, Type returnType, JsonSerializerOptions? options) => JsonEngine.FromText(json, returnType, options);

    public static TValue Deserialize<TValue>(UInt8[] utf8Json) => Deserialize<TValue>(utf8Json, null);

    public static TValue Deserialize<TValue>(UInt8[] utf8Json, JsonSerializerOptions? options)
    {
        return Deserialize<TValue>(Encoding.UTF8.GetString(utf8Json), options);
    }

    public static TValue Deserialize<TValue>(Stream utf8Json) => Deserialize<TValue>(utf8Json, null);

    public static TValue Deserialize<TValue>(Stream utf8Json, JsonSerializerOptions? options)
    {
        MemoryStream copy = new MemoryStream();
        utf8Json.CopyTo(copy);
        return Deserialize<TValue>(copy.ToArray(), options);
    }

    public static TValue Deserialize<TValue>(JsonElement element) => Deserialize<TValue>(element, null);

    public static TValue Deserialize<TValue>(JsonElement element, JsonSerializerOptions? options)
    {
        JsonSerializerOptions o = options == null ? new JsonSerializerOptions() : options;
        return (TValue)JsonEngine.Read(element, typeof(TValue), o, "$");
    }

    public static TValue Deserialize<TValue>(JsonNode node) => Deserialize<TValue>(node, null);

    public static TValue Deserialize<TValue>(JsonNode node, JsonSerializerOptions? options)
    {
        return Deserialize<TValue>(node == null ? "null" : node.ToJsonString(), options);
    }

    // The value that the reader is on (the reader reads it to its end).
    public static TValue Deserialize<TValue>(Utf8JsonReader reader, JsonSerializerOptions? options)
    {
        JsonDocument doc = JsonDocument.ParseValue(reader);
        JsonSerializerOptions o = options == null ? new JsonSerializerOptions() : options;
        return (TValue)JsonEngine.Read(doc.RootElement, typeof(TValue), o, "$");
    }
}

////////// ////////// ////////// ////////// //////////

// A property or a field of a type, as the JSON has it.
internal class JsonMember
{
    public String Name = "";           // The name in the JSON.
    public Property? Prop;
    public Field? Fld;
    public Type MemberType;
    public Int32 Order;
    public Boolean Ignore;
    public JsonIgnoreCondition Condition = JsonIgnoreCondition.Never;
    public Boolean CanRead;
    public Boolean CanWrite;
    public JsonConverter? Converter;

    public Object? Get(Object obj) => Prop != null ? Prop.GetValue(obj) : Fld.GetValue(obj);

    public Void Set(Object obj, Object? value)
    {
        if (Prop != null)
            Prop.SetValue(obj, value);
        else
            Fld.SetValue(obj, value);
    }
}

// What the serializer knows of a type.
internal class JsonTypeInfo
{
    public Type TypeOf;
    public Int32 Kind;                 // See JsonKinds.
    public List<JsonMember> Members = new List<JsonMember>();
    public JsonConverter? Converter;
    public Method? Constructor;
}

internal static class JsonKinds
{
    public static Int32 ObjectKind => 0;
    public static Int32 BooleanKind => 1;
    public static Int32 StringKind => 2;
    public static Int32 IntegerKind => 3;
    public static Int32 FloatingKind => 4;
    public static Int32 CharKind => 5;
    public static Int32 DateTimeKind => 6;
    public static Int32 GuidKind => 7;
    public static Int32 EnumKind => 8;
    public static Int32 ArrayKind => 9;
    public static Int32 CollectionKind => 10;
    public static Int32 DictionaryKind => 11;
    public static Int32 ElementKind => 12;
    public static Int32 NodeKind => 13;
    public static Int32 AnyKind => 14;
    public static Int32 NullableKind => 15;
    public static Int32 DecimalKind => 16;
    public static Int32 BytesKind => 17;
}

////////// ////////// ////////// ////////// //////////

// The values of the types by their names: the numbers, the enums.
internal static class JsonValues
{
    public static Int32 KindOf(Type t)
    {
        String name = t.NameInAssembly;

        switch (name)
        {
            case "Boolean":
                return JsonKinds.BooleanKind;

            case "String":
                return JsonKinds.StringKind;

            case "Int8":
            case "UInt8":
            case "Int16":
            case "UInt16":
            case "Int32":
            case "UInt32":
            case "Int64":
            case "UInt64":
                return JsonKinds.IntegerKind;

            case "Single":
            case "Double":
                return JsonKinds.FloatingKind;

            case "Decimal":
                return JsonKinds.DecimalKind;

            case "Char":
                return JsonKinds.CharKind;

            case "DateTime":
                return JsonKinds.DateTimeKind;

            case "Guid":
                return JsonKinds.GuidKind;

            case "Object":
                return JsonKinds.AnyKind;

            case "Text.Json.JsonElement":
                return JsonKinds.ElementKind;

            default:
                break;
        }

        if (t.IsEnum)
            return JsonKinds.EnumKind;

        if (t.IsArray)
            return t.GetElementType().NameInAssembly == "UInt8" ? JsonKinds.BytesKind : JsonKinds.ArrayKind;

        if (name.StartsWith("Nullable<"))
            return JsonKinds.NullableKind;

        if (name.StartsWith("Text.Json.Nodes."))
            return JsonKinds.NodeKind;

        if (t.IsClass || t.IsStruct)
        {
            Boolean add1 = HasMethod(t, "Add", 1);
            Boolean add2 = HasMethod(t, "Add", 2);

            if (add2 && HasMethod(t, "ContainsKey", 1) && HasMethod(t, "GetEnumerator", 0))
                return JsonKinds.DictionaryKind;

            if (add1 && HasMethod(t, "GetEnumerator", 0))
                return JsonKinds.CollectionKind;

            if (HasMethod(t, "GetEnumerator", 0) && !add1 && IsQueueOrStack(t))
                return JsonKinds.CollectionKind;
        }

        return JsonKinds.ObjectKind;
    }

    // Queue<T> and Stack<T> have Enqueue and Push, not Add.
    private static Boolean IsQueueOrStack(Type t) => HasMethod(t, "Enqueue", 1) || HasMethod(t, "Push", 1);

    public static Boolean HasMethod(Type t, String name, Int32 parameters)
    {
        Array<Method> methods = t.GetMethods(name);

        for (Int32 k = 0; k < methods.Length; k++)
        {
            if (methods[k].IsPublic && !methods[k].IsStatic && methods[k].GetParameters().Length == parameters)
                return true;
        }

        return false;
    }

    public static Method? FindMethod(Type t, String name, Int32 parameters)
    {
        Array<Method> methods = t.GetMethods(name);

        for (Int32 k = 0; k < methods.Length; k++)
        {
            if (methods[k].IsPublic && !methods[k].IsStatic && methods[k].GetParameters().Length == parameters)
                return methods[k];
        }

        return null;
    }

    // ---- Enums

    public static String EnumName(Object? value) => Utilities.ObjectUtility.ToString(value);

    public static Int64 EnumNumber(Object value) => Internal.Enum_GetNumber(value);

    public static Object? EnumFromName(Type type, String name)
    {
        try
        {
            return Enum.Parse(type, name, true);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public static Object EnumFromNumber(Type type, Int64 number)
    {
        return Enum.Parse(type, number.ToString(), false);
    }

    // ---- Numbers

    // The box of a number of the type, made of the text of a JSON number; null when it does not fit the type.
    public static Object? NumberOf(String typeName, String text)
    {
        switch (typeName)
        {
            case "Int32":
            {
                Int32 v;
                return Int32.TryParse(text, out v) ? (Object)v : null;
            }

            case "Int64":
            {
                Int64 v;
                return Int64.TryParse(text, out v) ? (Object)v : null;
            }

            case "UInt32":
            {
                UInt32 v;
                return UInt32.TryParse(text, out v) ? (Object)v : null;
            }

            case "UInt64":
            {
                UInt64 v;
                return UInt64.TryParse(text, out v) ? (Object)v : null;
            }

            case "Int16":
            {
                Int16 v;
                return Int16.TryParse(text, out v) ? (Object)v : null;
            }

            case "UInt16":
            {
                UInt16 v;
                return UInt16.TryParse(text, out v) ? (Object)v : null;
            }

            case "UInt8":
            {
                UInt8 v;
                return UInt8.TryParse(text, out v) ? (Object)v : null;
            }

            case "Int8":
            {
                Int8 v;
                return Int8.TryParse(text, out v) ? (Object)v : null;
            }

            case "Double":
            {
                Double v;
                return Double.TryParse(text, out v) && !Double.IsInfinity(v) ? (Object)v : null;
            }

            case "Single":
            {
                Single v;
                return Single.TryParse(text, out v) && !Single.IsInfinity(v) ? (Object)v : null;
            }

            case "Decimal":
            {
                Decimal v;
                return Decimal.TryParse(text, out v) ? (Object)v : null;
            }

            default:
                return null;
        }
    }
}
