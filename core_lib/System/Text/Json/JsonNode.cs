/*
 *  System.dll
 *
 *  System.Text.Json.Nodes: a JSON document that is changed: JsonObject, JsonArray, JsonValue (the nodes of a tree), made by hand or parsed.
 */

namespace Text.Json.Nodes;

using Collections;
using IO;
using Reflection;
using Utilities;

////////// ////////// ////////// ////////// //////////

public class JsonNodeOptions
{
    public JsonNodeOptions() { }

    // The names of the properties are compared without the case.
    public Boolean PropertyNameCaseInsensitive { get; set; }
}

////////// ////////// ////////// ////////// //////////

public abstract class JsonNode : IStringable
{
    internal JsonNode() { }

    private JsonNode? __parent;

    public JsonNode? Parent => __parent;

    internal Void SetParent(JsonNode? parent)
    {
        __parent = parent;
    }

    public JsonNode Root
    {
        get
        {
            JsonNode node = this;

            while (node.__parent != null)
                node = node.__parent;

            return node;
        }
    }

    public JsonNodeOptions? Options => null;

    // ---- What the node is

    internal abstract JsonValueKind Kind { get; }

    public JsonValueKind GetValueKind() => Kind;

    // The node as an object, an array or a value; an InvalidOperationException when it is not one.
    public JsonObject AsObject()
    {
        if (this is JsonObject)
            return (JsonObject)this;

        throw new InvalidOperationException("The node is a " + Type.GetType(this).Name + ", not a JsonObject.");
    }

    public JsonArray AsArray()
    {
        if (this is JsonArray)
            return (JsonArray)this;

        throw new InvalidOperationException("The node is a " + Type.GetType(this).Name + ", not a JsonArray.");
    }

    public JsonValue AsValue()
    {
        if (this is JsonValue)
            return (JsonValue)this;

        throw new InvalidOperationException("The node is a " + Type.GetType(this).Name + ", not a JsonValue.");
    }

    // The item of an array, the property of an object (null when it has none).
    public virtual JsonNode? this[Int32 index]
    {
        get { throw new InvalidOperationException("The node is not a JsonArray."); }
        set { throw new InvalidOperationException("The node is not a JsonArray."); }
    }

    public virtual JsonNode? this[String propertyName]
    {
        get { throw new InvalidOperationException("The node is not a JsonObject."); }
        set { throw new InvalidOperationException("The node is not a JsonObject."); }
    }

    // The value as the type: a JsonValue made of the value, or one that was parsed.
    public T GetValue<T>()
    {
        Object? v = GetValueCore(typeof(T));
        return (T)v;
    }

    internal virtual Object? GetValueCore(Type target)
    {
        throw new InvalidOperationException("The node is not a JsonValue.");
    }

    // ---- The path

    // $.a[2].b : the way from the root.
    public String GetPath()
    {
        if (__parent == null)
            return "$";

        String path = __parent.GetPath();

        if (__parent is JsonObject)
            return path + "." + ((JsonObject)__parent).NameOf(this);

        if (__parent is JsonArray)
            return path + "[" + ((JsonArray)__parent).IndexOfNode(this) + "]";

        return path;
    }

    // ---- Text

    public abstract Void WriteTo(Utf8JsonWriter writer);

    public String ToJsonString() => ToJsonString(null);

    public String ToJsonString(JsonWriterOptions? options)
    {
        StringWriter sw = new StringWriter();
        Utf8JsonWriter writer = new Utf8JsonWriter(sw, options);
        WriteTo(writer);
        writer.Flush();
        return sw.ToString();
    }

    // The JSON of the node, indented; a string is its characters (not quoted).
    public String ToString() => ToStringCore();

    internal virtual String ToStringCore() => ToJsonString(__IndentedOptions());

    private static JsonWriterOptions __IndentedOptions()
    {
        JsonWriterOptions o = new JsonWriterOptions();
        o.Indented = true;
        return o;
    }

    public abstract JsonNode DeepClone();

    // Whether the two nodes are the same JSON (the properties of an object in any order).
    public static Boolean DeepEquals(JsonNode? node1, JsonNode? node2)
    {
        if (node1 == null || node2 == null)
            return node1 == null && node2 == null;

        return node1.__Equals(node2);
    }

    internal abstract Boolean __Equals(JsonNode other);

    // ---- Parsing

    public static JsonNode? Parse(String json) => Parse(json, null, null);

    public static JsonNode? Parse(String json, JsonNodeOptions? nodeOptions, JsonDocumentOptions? documentOptions)
    {
        if (json == null)
            throw new ArgumentException("json");

        JsonDocument doc = JsonDocument.Parse(json, documentOptions);
        return FromElement(doc.RootElement);
    }

    public static JsonNode? Parse(UInt8[] utf8Json) => Parse(Encoding.UTF8.GetString(utf8Json), null, null);

    public static JsonNode? Parse(Stream utf8Json)
    {
        MemoryStream copy = new MemoryStream();
        utf8Json.CopyTo(copy);
        return Parse(copy.ToArray());
    }

    // The node of an element (a copy: the nodes are changed).
    public static JsonNode? FromElement(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
            {
                JsonObject obj = new JsonObject();

                foreach (JsonProperty p in element.EnumerateObject())
                    obj.Add(p.Name, FromElement(p.Value));

                return obj;
            }

            case JsonValueKind.Array:
            {
                JsonArray arr = new JsonArray();

                foreach (JsonElement item in element.EnumerateArray())
                    arr.Add(FromElement(item));

                return arr;
            }

            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;

            default:
                return JsonValue.FromElement(element);
        }
    }

    // ---- The nodes of the values

    public static implicit operator JsonNode(String? value) => value == null ? null : JsonValue.Create(value);

    public static implicit operator JsonNode(Boolean value) => JsonValue.Create(value);

    public static implicit operator JsonNode(Int32 value) => JsonValue.Create(value);

    public static implicit operator JsonNode(Int64 value) => JsonValue.Create(value);

    public static implicit operator JsonNode(Double value) => JsonValue.Create(value);

    public static implicit operator JsonNode(Single value) => JsonValue.Create(value);

    public static implicit operator JsonNode(Decimal value) => JsonValue.Create(value);

    public static implicit operator JsonNode(UInt32 value) => JsonValue.Create(value);

    public static implicit operator JsonNode(UInt64 value) => JsonValue.Create(value);

    public static implicit operator JsonNode(DateTime value) => JsonValue.Create(value);

    public static implicit operator JsonNode(Guid value) => JsonValue.Create(value);

    public static explicit operator String(JsonNode node) => node.GetValue<String>();

    public static explicit operator Boolean(JsonNode node) => node.GetValue<Boolean>();

    public static explicit operator Int32(JsonNode node) => node.GetValue<Int32>();

    public static explicit operator Int64(JsonNode node) => node.GetValue<Int64>();

    public static explicit operator Double(JsonNode node) => node.GetValue<Double>();

    public static explicit operator Single(JsonNode node) => node.GetValue<Single>();

    public static explicit operator Decimal(JsonNode node) => node.GetValue<Decimal>();
}

////////// ////////// ////////// ////////// //////////

// A node that is a string, a number, true, false: it holds the value that was given or the text that was parsed.
public sealed class JsonValue : JsonNode
{
    private JsonValue(JsonValueKind kind, String text, Object? value)
    {
        __kind = kind;
        __text = text;
        __value = value;
    }

    internal override JsonValueKind Kind => __kind;

    public static JsonValue? Create(String? value) => value == null ? null : new JsonValue(JsonValueKind.String, value, value);

    public static JsonValue Create(Boolean value) => new JsonValue(value ? JsonValueKind.True : JsonValueKind.False, value ? "true" : "false", value);

    public static JsonValue Create(Int32 value) => new JsonValue(JsonValueKind.Number, value.ToString(), value);

    public static JsonValue Create(Int64 value) => new JsonValue(JsonValueKind.Number, value.ToString(), value);

    public static JsonValue Create(UInt32 value) => new JsonValue(JsonValueKind.Number, value.ToString(), value);

    public static JsonValue Create(UInt64 value) => new JsonValue(JsonValueKind.Number, value.ToString(), value);

    public static JsonValue Create(Decimal value) => new JsonValue(JsonValueKind.Number, value.ToString(), value);

    public static JsonValue Create(Double value)
    {
        if (Double.IsNaN(value) || Double.IsInfinity(value))
            throw new ArgumentException("Writing " + value + " is not valid JSON: a number is finite.");

        return new JsonValue(JsonValueKind.Number, value.ToString(), value);
    }

    public static JsonValue Create(Single value)
    {
        if (Single.IsNaN(value) || Single.IsInfinity(value))
            throw new ArgumentException("Writing " + value + " is not valid JSON: a number is finite.");

        return new JsonValue(JsonValueKind.Number, value.ToString(), value);
    }

    public static JsonValue Create(DateTime value) => new JsonValue(JsonValueKind.String, JsonDates.Format(value), value);

    public static JsonValue Create(Guid value) => new JsonValue(JsonValueKind.String, value.ToString(), value);

    // The value of an element that is a string, a number, true or false.
    internal new static JsonValue FromElement(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return new JsonValue(JsonValueKind.String, element.GetString(), null);

            case JsonValueKind.Number:
                return new JsonValue(JsonValueKind.Number, element.GetRawText(), null);

            case JsonValueKind.True:
                return new JsonValue(JsonValueKind.True, "true", null);

            default:
                return new JsonValue(JsonValueKind.False, "false", null);
        }
    }

    // The value as the type: it is the one that the node was made of, or it is converted from the text (a number that is parsed is an Int32, a
    // Double, a String ...).
    internal override Object? GetValueCore(Type target)
    {
        Object? v = __value;

        if (v != null && Type.GetType(v) == target)
            return v;

        Object? converted = __Convert(target);

        if (converted == null)
            throw new InvalidOperationException("The value of the node (" + __kind + ") cannot be converted to " + target.NameInAssembly + ".");

        return converted;
    }

    private Object? __Convert(Type target)
    {
        String name = target.NameInAssembly;

        if (__kind == JsonValueKind.String)
        {
            switch (name)
            {
                case "String":
                    return __text;

                case "DateTime":
                {
                    DateTime d;
                    return JsonDates.TryParse(__text, out d) ? (Object)d : null;
                }

                case "Guid":
                {
                    Guid g;
                    return Guid.TryParse(__text, out g) ? (Object)g : null;
                }

                default:
                    return null;
            }
        }

        if (__kind == JsonValueKind.True || __kind == JsonValueKind.False)
            return name == "Boolean" ? (Object)(__kind == JsonValueKind.True) : null;

        // A number.
        switch (name)
        {
            case "Int32":
            {
                Int32 v;
                return Int32.TryParse(__text, out v) ? (Object)v : null;
            }

            case "Int64":
            {
                Int64 v;
                return Int64.TryParse(__text, out v) ? (Object)v : null;
            }

            case "UInt32":
            {
                UInt32 v;
                return UInt32.TryParse(__text, out v) ? (Object)v : null;
            }

            case "UInt64":
            {
                UInt64 v;
                return UInt64.TryParse(__text, out v) ? (Object)v : null;
            }

            case "Double":
            {
                Double v;
                return Double.TryParse(__text, out v) ? (Object)v : null;
            }

            case "Single":
            {
                Single v;
                return Single.TryParse(__text, out v) ? (Object)v : null;
            }

            case "Decimal":
            {
                Decimal v;
                return Decimal.TryParse(__text, out v) ? (Object)v : null;
            }

            case "Int16":
            {
                Int16 v;
                return Int16.TryParse(__text, out v) ? (Object)v : null;
            }

            case "UInt16":
            {
                UInt16 v;
                return UInt16.TryParse(__text, out v) ? (Object)v : null;
            }

            case "UInt8":
            {
                UInt8 v;
                return UInt8.TryParse(__text, out v) ? (Object)v : null;
            }

            case "Int8":
            {
                Int8 v;
                return Int8.TryParse(__text, out v) ? (Object)v : null;
            }

            default:
                return null;
        }
    }

    public Boolean TryGetValue<T>(out T value)
    {
        value = default(T);

        try
        {
            value = GetValue<T>();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    // The text of the value: the string, the number as it is written.
    internal String Text => __text;

    internal override String ToStringCore() => __text;

    public override Void WriteTo(Utf8JsonWriter writer)
    {
        switch (__kind)
        {
            case JsonValueKind.String:
                writer.WriteStringValue(__text);
                break;

            case JsonValueKind.Number:
                writer.WriteRawValue(__text, true);
                break;

            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;

            default:
                writer.WriteBooleanValue(false);
                break;
        }
    }

    public override JsonNode DeepClone() => new JsonValue(__kind, __text, __value);

    internal override Boolean __Equals(JsonNode other)
    {
        if (!(other is JsonValue) || ((JsonValue)other).__kind != __kind)
            return false;

        JsonValue v = (JsonValue)other;

        if (__kind == JsonValueKind.Number)
        {
            Decimal a, b;

            if (Decimal.TryParse(__text, out a) && Decimal.TryParse(v.__text, out b))
                return a == b;

            Double x, y;
            return Double.TryParse(__text, out x) && Double.TryParse(v.__text, out y) && x == y;
        }

        return __text == v.__text;
    }

    private JsonValueKind __kind;
    private String __text;
    private Object? __value;
}

////////// ////////// ////////// ////////// //////////

public sealed class JsonArray : JsonNode, IEnumerable<JsonNode?>
{
    public JsonArray()
    {
        __items = new List<JsonNode?>();
    }

    public JsonArray(JsonNode?[] items)
    {
        __items = new List<JsonNode?>();

        for (Int32 k = 0; k < items.Length; k++)
            Add(items[k]);
    }

    internal override JsonValueKind Kind => JsonValueKind.Array;

    public Int32 Count => __items.Count;

    public override JsonNode? this[Int32 index]
    {
        get
        {
            if (index < 0 || index >= __items.Count)
                throw new OutOfRangeException();

            return __items[index];
        }
        set
        {
            if (index < 0 || index >= __items.Count)
                throw new OutOfRangeException();

            __Attach(value);
            JsonNode? old = __items[index];

            if (old != null)
                old.SetParent(null);

            __items[index] = value;
        }
    }

    private Void __Attach(JsonNode? node)
    {
        if (node == null)
            return;

        if (node.Parent != null)
            throw new InvalidOperationException("The node already has a parent: a node is in one array or object.");

        node.SetParent(this);
    }

    public Void Add(JsonNode? item)
    {
        __Attach(item);
        __items.Add(item);
    }

    public Void Insert(Int32 index, JsonNode? item)
    {
        __Attach(item);
        __items.Insert(index, item);
    }

    public Boolean Remove(JsonNode? item)
    {
        Int32 at = __items.IndexOf(item);

        if (at < 0)
            return false;

        RemoveAt(at);
        return true;
    }

    public Void RemoveAt(Int32 index)
    {
        JsonNode? old = this[index];

        if (old != null)
            old.SetParent(null);

        __items.RemoveAt(index);
    }

    public Void Clear()
    {
        for (Int32 k = 0; k < __items.Count; k++)
        {
            if (__items[k] != null)
                __items[k].SetParent(null);
        }

        __items.Clear();
    }

    public Boolean Contains(JsonNode? item) => __items.IndexOf(item) >= 0;

    public Int32 IndexOf(JsonNode? item) => __items.IndexOf(item);

    internal Int32 IndexOfNode(JsonNode node) => __items.IndexOf(node);

    public IEnumerator<JsonNode?> GetEnumerator() => __items.GetEnumerator();

    public override Void WriteTo(Utf8JsonWriter writer)
    {
        writer.WriteStartArray();

        for (Int32 k = 0; k < __items.Count; k++)
        {
            if (__items[k] == null)
                writer.WriteNullValue();
            else
                __items[k].WriteTo(writer);
        }

        writer.WriteEndArray();
    }

    public override JsonNode DeepClone()
    {
        JsonArray copy = new JsonArray();

        for (Int32 k = 0; k < __items.Count; k++)
            copy.Add(__items[k] == null ? null : __items[k].DeepClone());

        return copy;
    }

    internal override Boolean __Equals(JsonNode other)
    {
        if (!(other is JsonArray) || ((JsonArray)other).Count != Count)
            return false;

        JsonArray a = (JsonArray)other;

        for (Int32 k = 0; k < __items.Count; k++)
        {
            if (!JsonNode.DeepEquals(__items[k], a.__items[k]))
                return false;
        }

        return true;
    }

    private List<JsonNode?> __items;
}

////////// ////////// ////////// ////////// //////////

// An object: the properties in the order they were added; the name of a property is once.
public sealed class JsonObject : JsonNode, IEnumerable<KeyValuePair<String, JsonNode?>>
{
    public JsonObject()
    {
        __names = new List<String>();
        __values = new List<JsonNode?>();
    }

    public JsonObject(JsonNodeOptions? options)
    {
        __names = new List<String>();
        __values = new List<JsonNode?>();
        __insensitive = options != null && options.PropertyNameCaseInsensitive;
    }

    internal override JsonValueKind Kind => JsonValueKind.Object;

    public Int32 Count => __names.Count;

    private Int32 __Find(String name)
    {
        for (Int32 k = 0; k < __names.Count; k++)
        {
            if (__insensitive ? __names[k].ToLower() == name.ToLower() : __names[k] == name)
                return k;
        }

        return -1;
    }

    // The property of the name, null when it has none or it is null; the setter adds or replaces it.
    public override JsonNode? this[String propertyName]
    {
        get
        {
            if (propertyName == null)
                throw new ArgumentException("propertyName");

            Int32 at = __Find(propertyName);
            return at < 0 ? null : __values[at];
        }
        set
        {
            if (propertyName == null)
                throw new ArgumentException("propertyName");

            Int32 at = __Find(propertyName);

            if (at < 0)
            {
                Add(propertyName, value);
                return;
            }

            if (__values[at] == value)
                return;

            __Attach(value);

            if (__values[at] != null)
                __values[at].SetParent(null);

            __values[at] = value;
        }
    }

    private Void __Attach(JsonNode? node)
    {
        if (node == null)
            return;

        if (node.Parent != null)
            throw new InvalidOperationException("The node already has a parent: a node is in one array or object.");

        node.SetParent(this);
    }

    public Void Add(String propertyName, JsonNode? value)
    {
        if (propertyName == null)
            throw new ArgumentException("propertyName");

        if (__Find(propertyName) >= 0)
            throw new ArgumentException("An item with the same key has already been added. Key: " + propertyName);

        __Attach(value);
        __names.Add(propertyName);
        __values.Add(value);
    }

    public Boolean ContainsKey(String propertyName) => __Find(propertyName) >= 0;

    public Boolean TryGetPropertyValue(String propertyName, out JsonNode? jsonNode)
    {
        Int32 at = __Find(propertyName);
        jsonNode = at < 0 ? null : __values[at];
        return at >= 0;
    }

    public Boolean Remove(String propertyName)
    {
        Int32 at = __Find(propertyName);

        if (at < 0)
            return false;

        if (__values[at] != null)
            __values[at].SetParent(null);

        __names.RemoveAt(at);
        __values.RemoveAt(at);
        return true;
    }

    public Void Clear()
    {
        for (Int32 k = 0; k < __values.Count; k++)
        {
            if (__values[k] != null)
                __values[k].SetParent(null);
        }

        __names.Clear();
        __values.Clear();
    }

    internal String NameOf(JsonNode node)
    {
        for (Int32 k = 0; k < __values.Count; k++)
        {
            if (__values[k] == node)
                return __names[k];
        }

        return "";
    }

    public IEnumerator<KeyValuePair<String, JsonNode?>> GetEnumerator()
    {
        List<KeyValuePair<String, JsonNode?>> list = new List<KeyValuePair<String, JsonNode?>>();

        for (Int32 k = 0; k < __names.Count; k++)
            list.Add(new KeyValuePair<String, JsonNode?>(__names[k], __values[k]));

        return list.GetEnumerator();
    }

    public override Void WriteTo(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();

        for (Int32 k = 0; k < __names.Count; k++)
        {
            writer.WritePropertyName(__names[k]);

            if (__values[k] == null)
                writer.WriteNullValue();
            else
                __values[k].WriteTo(writer);
        }

        writer.WriteEndObject();
    }

    public override JsonNode DeepClone()
    {
        JsonObject copy = new JsonObject();
        copy.__insensitive = __insensitive;

        for (Int32 k = 0; k < __names.Count; k++)
            copy.Add(__names[k], __values[k] == null ? null : __values[k].DeepClone());

        return copy;
    }

    internal override Boolean __Equals(JsonNode other)
    {
        if (!(other is JsonObject) || ((JsonObject)other).Count != Count)
            return false;

        JsonObject o = (JsonObject)other;

        for (Int32 k = 0; k < __names.Count; k++)
        {
            JsonNode? theirs;

            if (!o.TryGetPropertyValue(__names[k], out theirs) || !JsonNode.DeepEquals(__values[k], theirs))
                return false;
        }

        return true;
    }

    private List<String> __names;
    private List<JsonNode?> __values;
    private Boolean __insensitive;
}
