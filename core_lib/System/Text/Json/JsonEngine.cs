/*
 *  System.dll
 *
 *  JsonEngine: what JsonSerializer does (the types by reflection, the values to the writer, the elements to the values).
 */

namespace Text.Json;

using Collections;
using IO;
using Reflection;
using Text.Json.Nodes;
using Utilities;

////////// ////////// ////////// ////////// //////////

internal static class JsonEngine
{
    // ---- Text

    public static String ToText(Object? value, Type inputType, JsonSerializerOptions? options)
    {
        JsonSerializerOptions o = options == null ? new JsonSerializerOptions() : options;
        StringWriter sw = new StringWriter();
        Utf8JsonWriter writer = new Utf8JsonWriter(sw, o.ToWriterOptions());
        Write(writer, value, inputType, o);
        writer.Flush();
        return sw.ToString();
    }

    public static Object? FromText(String json, Type returnType, JsonSerializerOptions? options)
    {
        if (json == null)
            throw new ArgumentException("json");

        JsonSerializerOptions o = options == null ? new JsonSerializerOptions() : options;
        JsonDocument doc = JsonDocument.Parse(json, o.ToDocumentOptions());
        return Read(doc.RootElement, returnType, o, "$");
    }

    // ---- The information of a type

    public static JsonTypeInfo InfoOf(Type type, JsonSerializerOptions options)
    {
        JsonTypeInfo info = new JsonTypeInfo();
        info.TypeOf = type;
        info.Converter = ConverterOf(type, options);
        info.Kind = JsonValues.KindOf(type);

        if (info.Converter != null || info.Kind != JsonKinds.ObjectKind)
            return info;

        __AddMembers(type, options, info);
        info.Members.Sort((a, b) => a.Order < b.Order ? -1 : (a.Order > b.Order ? 1 : 0));
        return info;
    }

    // The converter of the user for the type: the one of the options, or the one of an attribute of the type.
    public static JsonConverter? ConverterOf(Type type, JsonSerializerOptions options)
    {
        for (Int32 k = 0; k < options.Converters.Count; k++)
        {
            if (options.Converters[k].CanConvert(type))
                return options.Converters[k];
        }

        Array<Attribute> attributes = type.GetAttributes(typeof(JsonConverterAttribute));

        if (attributes.Length > 0)
            return MakeConverter(((JsonConverterAttribute)attributes[0]).ConverterType);

        return null;
    }

    private static JsonConverter MakeConverter(Type converterType)
    {
        Array<Method> methods = converterType.GetMethods();

        for (Int32 k = 0; k < methods.Length; k++)
        {
            if (methods[k].IsConstructor && methods[k].GetParameters().Length == 0)
                return (JsonConverter)methods[k].NewInstance(new Object?[0]);
        }

        throw new InvalidOperationException("The converter " + converterType.FullName + " has no constructor without parameters.");
    }

    // The properties (and the fields) of the type and of its base types, the base types first.
    private static Void __AddMembers(Type type, JsonSerializerOptions options, JsonTypeInfo info)
    {
        if (type.BaseType != null && type.BaseType.FullName != "Object" && type.BaseType.FullName != "ValueType")
            __AddMembers(type.BaseType, options, info);

        Array<Property> props = type.GetProperties();

        for (Int32 k = 0; k < props.Length; k++)
        {
            Property p = props[k];

            if (p.IsStatic || p.GetIndexParameters().Length > 0 || p.PropertyType == null)
                continue;

            Method? getter = p.GetMethod;
            Method? setter = p.SetMethod;
            Boolean include = p.GetAttributes(typeof(JsonIncludeAttribute)).Length > 0;
            Boolean publicGet = getter != null && getter.IsPublic;
            Boolean publicSet = setter != null && setter.IsPublic;

            if (!publicGet && !publicSet && !include)
                continue;

            JsonMember m = __Member(p.Name, p, null, p.PropertyType, options);
            m.CanRead = getter != null && (publicGet || include);
            m.CanWrite = setter != null && (publicSet || include);
            __AddOrReplace(info, m);
        }

        Array<Field> fields = type.GetFields();

        for (Int32 k = 0; k < fields.Length; k++)
        {
            Field f = fields[k];

            if (f.IsStatic || f.IsConst || f.FieldType == null || f.Name.StartsWith("__"))
                continue;

            Boolean include = f.GetAttributes(typeof(JsonIncludeAttribute)).Length > 0;

            if (!(f.IsPublic && options.IncludeFields) && !include)
                continue;

            JsonMember m = __Member(f.Name, null, f, f.FieldType, options);
            m.CanRead = true;
            m.CanWrite = !f.IsReadOnly;
            __AddOrReplace(info, m);
        }
    }

    private static JsonMember __Member(String name, Property? p, Field? f, Type memberType, JsonSerializerOptions options)
    {
        ReflectionInfo source = p != null ? (ReflectionInfo)p : (ReflectionInfo)f;
        JsonMember m = new JsonMember();
        m.Prop = p;
        m.Fld = f;
        m.MemberType = memberType;

        Array<Attribute> names = source.GetAttributes(typeof(JsonPropertyNameAttribute));

        if (names.Length > 0)
            m.Name = ((JsonPropertyNameAttribute)names[0]).Name;
        else
            m.Name = options.PropertyNamingPolicy == null ? name : options.PropertyNamingPolicy.ConvertName(name);

        Array<Attribute> ignores = source.GetAttributes(typeof(JsonIgnoreAttribute));

        if (ignores.Length > 0)
        {
            JsonIgnoreCondition c = ((JsonIgnoreAttribute)ignores[0]).Condition;

            if (c == JsonIgnoreCondition.Never)
                m.Ignore = true;
            else
                m.Condition = c;
        }
        else
        {
            m.Condition = options.IgnoreCondition;
        }

        Array<Attribute> orders = source.GetAttributes(typeof(JsonPropertyOrderAttribute));

        if (orders.Length > 0)
            m.Order = ((JsonPropertyOrderAttribute)orders[0]).Order;

        Array<Attribute> converters = source.GetAttributes(typeof(JsonConverterAttribute));

        if (converters.Length > 0)
            m.Converter = MakeConverter(((JsonConverterAttribute)converters[0]).ConverterType);

        return m;
    }

    // A member of a derived type replaces the one of its base type that has the name (new, override).
    private static Void __AddOrReplace(JsonTypeInfo info, JsonMember m)
    {
        for (Int32 k = 0; k < info.Members.Count; k++)
        {
            if (info.Members[k].Name == m.Name)
            {
                info.Members[k] = m;
                return;
            }
        }

        info.Members.Add(m);
    }

    // ---- Writing

    public static Void Write(Utf8JsonWriter writer, Object? value, Type declared, JsonSerializerOptions options)
    {
        // A ReferenceHandler: the objects that are met are kept by a copy of the options (the options of the program are not changed).
        if (options.ReferenceHandler != null && options.State == null)
            options = options.WithState();

        WriteValue(writer, value, declared, options, 0);
    }

    private static JsonException __Cycle(Int32 depth)
    {
        return new JsonException("A possible object cycle was detected. This can either be due to a cycle or if the object depth is larger than the maximum allowed depth of " + depth + ".");
    }

    public static Void WriteValue(Utf8JsonWriter writer, Object? value, Type declared, JsonSerializerOptions options, Int32 depth)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }

        if (depth > options.Depth)
            throw __Cycle(options.Depth);

        // The type that the object has: the declared one is a base or an interface.
        Type type = Type.GetType(value);
        JsonConverter? converter = ConverterOf(type, options);

        if (converter != null)
        {
            converter.WriteObject(writer, value, options);
            return;
        }

        Int32 kind = JsonValues.KindOf(type);

        // The writer does not open a container deeper than the maximum depth: the error is the one of a cycle.
        if (depth >= options.Depth && (kind == JsonKinds.ObjectKind || kind == JsonKinds.ArrayKind || kind == JsonKinds.CollectionKind || kind == JsonKinds.DictionaryKind))
            throw __Cycle(options.Depth);

        JsonReferenceState? state = options.State;
        Int32 id = 0;
        Boolean pushed = false;

        // The objects that are reached again: written as a reference (Preserve), or as null when they are being written (IgnoreCycles).
        if (state != null && __IsReference(type, kind))
        {
            if (options.ReferenceHandler.Mode == 2)
            {
                if (state.OnStack(value))
                {
                    writer.WriteNullValue();
                    return;
                }

                state.Stack.Add(value);
                pushed = true;
            }
            else
            {
                Int32 known;
                if (state.Ids.TryGetValue(value, out known))
                {
                    writer.WriteStartObject();
                    writer.WriteString("$ref", known.ToString());
                    writer.WriteEndObject();
                    return;
                }

                state.Next = state.Next + 1;
                id = state.Next;
                state.Ids[value] = id;
            }
        }

        try
        {
            WriteKind(writer, value, type, kind, options, depth, declared, id);
        }
        finally
        {
            if (pushed)
                state.Stack.RemoveAt(state.Stack.Count - 1);
        }
    }

    // The objects of the classes, the arrays, the collections and the dictionaries are references (the strings, the numbers, the structs are values).
    private static Boolean __IsReference(Type type, Int32 kind)
    {
        if (kind == JsonKinds.ObjectKind)
            return !type.IsStruct;

        return kind == JsonKinds.ArrayKind || kind == JsonKinds.CollectionKind || kind == JsonKinds.DictionaryKind;
    }

    // The type of the items that a collection has (the parameter of its Add, Enqueue or Push), Object when it is not known.
    private static Type ElementTypeOf(Type collection)
    {
        Method? add = JsonValues.FindMethod(collection, "Add", 1);

        if (add == null)
            add = JsonValues.FindMethod(collection, "Enqueue", 1);

        if (add == null)
            add = JsonValues.FindMethod(collection, "Push", 1);

        return add == null? typeof(Object) : add.GetParameters()[0].ParameterType;
    }

    // The type of the values of a dictionary.
    private static Type ValueTypeOf(Type dictionary)
    {
        Method? add = JsonValues.FindMethod(dictionary, "Add", 2);
        return add == null? typeof(Object) : add.GetParameters()[1].ParameterType;
    }

    public static Void WriteKind(Utf8JsonWriter writer, Object value, Type type, Int32 kind, JsonSerializerOptions options, Int32 depth)
    {
        WriteKind(writer, value, type, kind, options, depth, null, 0);
    }

    // `declared` is the type that the value was declared with (for the discriminator of a polymorphic type), `id` the $id that is written (Preserve).
    public static Void WriteKind(Utf8JsonWriter writer, Object value, Type type, Int32 kind, JsonSerializerOptions options, Int32 depth, Type? declared, Int32 id)
    {
        switch (kind)
        {
            case 1:
                writer.WriteBooleanValue((Boolean)value);
                break;

            case 2:
                writer.WriteStringValue((String)value);
                break;

            case 3:
                WriteInteger(writer, value, type.FullName, options);
                break;

            case 4:
            case 16:
                WriteFloating(writer, value, type.FullName, options);
                break;

            case 5:
                writer.WriteStringValue(((Char)value).ToString());
                break;

            case 6:
                writer.WriteStringValue((DateTime)value);
                break;

            case 7:
                writer.WriteStringValue((Guid)value);
                break;

            case 8:
                writer.WriteNumberValue(JsonValues.EnumNumber(value));
                break;

            case 9:
                WriteArray(writer, (Array)value, options, depth, id);
                break;

            case 10:
                WriteCollection(writer, value, type, options, depth, id);
                break;

            case 11:
                WriteDictionary(writer, value, type, options, depth, id);
                break;

            case 12:
                ((JsonElement)value).WriteTo(writer);
                break;

            case 13:
                ((JsonNode)value).WriteTo(writer);
                break;

            case 14:
                writer.WriteStartObject();
                writer.WriteEndObject();
                break;

            case 15:
                WriteNullable(writer, value, type, options, depth);
                break;

            case 17:
                writer.WriteBase64StringValue((UInt8[])value);
                break;

            default:
                WriteObject(writer, value, type, options, depth, declared, id);
                break;
        }
    }

    private static Void WriteInteger(Utf8JsonWriter writer, Object value, String typeName, JsonSerializerOptions options)
    {
        Boolean asString = options.Has(JsonNumberHandling.WriteAsString);

        if (asString)
            writer.WriteStringValue(Utilities.ObjectUtility.ToString(value));
        else if (typeName == "UInt64")
            writer.WriteNumberValue((UInt64)value);
        else if (typeName == "UInt32")
            writer.WriteNumberValue((UInt32)value);
        else if (typeName == "Int64")
            writer.WriteNumberValue((Int64)value);
        else if (typeName == "Int32")
            writer.WriteNumberValue((Int32)value);
        else if (typeName == "Int16")
            writer.WriteNumberValue((Int32)(Int16)value);
        else if (typeName == "UInt16")
            writer.WriteNumberValue((Int32)(UInt16)value);
        else if (typeName == "Int8")
            writer.WriteNumberValue((Int32)(Int8)value);
        else
            writer.WriteNumberValue((Int32)(UInt8)value);
    }

    private static Void WriteFloating(Utf8JsonWriter writer, Object value, String typeName, JsonSerializerOptions options)
    {
        Boolean asString = options.Has(JsonNumberHandling.WriteAsString);

        if (typeName == "Decimal")
        {
            if (asString)
                writer.WriteStringValue(((Decimal)value).ToString());
            else
                writer.WriteNumberValue((Decimal)value);

            return;
        }

        Double d = typeName == "Single" ? (Double)(Single)value : (Double)value;

        if (Double.IsNaN(d) || Double.IsInfinity(d))
        {
            if (options.Has(JsonNumberHandling.AllowNamedFloatingPointLiterals))
            {
                writer.WriteStringValue(Double.IsNaN(d) ? "NaN" : (d > 0 ? "Infinity" : "-Infinity"));
                return;
            }

            throw new ArgumentException("Writing " + d + " is not valid JSON: a number is finite.");
        }

        if (asString)
            writer.WriteStringValue(typeName == "Single" ? ((Single)value).ToString() : d.ToString());
        else if (typeName == "Single")
            writer.WriteNumberValue((Single)value);
        else
            writer.WriteNumberValue(d);
    }

    // The array of a value that has an id is an object that has $id and $values.
    private static Void __StartList(Utf8JsonWriter writer, Int32 id)
    {
        if (id > 0)
        {
            writer.WriteStartObject();
            writer.WriteString("$id", id.ToString());
            writer.WritePropertyName("$values");
        }

        writer.WriteStartArray();
    }

    private static Void __EndList(Utf8JsonWriter writer, Int32 id)
    {
        writer.WriteEndArray();

        if (id > 0)
            writer.WriteEndObject();
    }

    private static Void WriteArray(Utf8JsonWriter writer, Array array, JsonSerializerOptions options, Int32 depth, Int32 id)
    {
        __StartList(writer, id);
        Type element = Type.GetType(array).GetElementType();

        for (Int32 k = 0; k < array.Length; k++)
            WriteValue(writer, array.GetValue(k), element, options, depth + 1);

        __EndList(writer, id);
    }

    // The items of an object that has GetEnumerator: the enumerator is an object that has MoveNext and Current.
    private static Void EachItem(Object collection, Type type, Action<Object?> each)
    {
        Method getEnumerator = JsonValues.FindMethod(type, "GetEnumerator", 0);
        Object enumerator = getEnumerator.Invoke(collection, new Object?[0]);
        Type enumeratorType = Type.GetType(enumerator);
        Method moveNext = JsonValues.FindMethod(enumeratorType, "MoveNext", 0);
        Property current = enumeratorType.GetProperty("Current");

        while ((Boolean)moveNext.Invoke(enumerator, new Object?[0]))
            each(current.GetValue(enumerator));
    }

    private static Void WriteCollection(Utf8JsonWriter writer, Object collection, Type type, JsonSerializerOptions options, Int32 depth, Int32 id)
    {
        __StartList(writer, id);
        Type element = ElementTypeOf(type);
        EachItem(collection, type, item => WriteValue(writer, item, element, options, depth + 1));
        __EndList(writer, id);
    }

    private static Void WriteDictionary(Utf8JsonWriter writer, Object dictionary, Type type, JsonSerializerOptions options, Int32 depth, Int32 id)
    {
        writer.WriteStartObject();

        if (id > 0)
            writer.WriteString("$id", id.ToString());

        Type valueType = ValueTypeOf(type);

        EachItem(dictionary, type, pair =>
        {
            Type pairType = Type.GetType(pair);
            Object? key = pairType.GetProperty("Key").GetValue(pair);
            Object? item = pairType.GetProperty("Value").GetValue(pair);
            String name = KeyName(key);

            if (options.DictionaryKeyPolicy != null)
                name = options.DictionaryKeyPolicy.ConvertName(name);

            writer.WritePropertyName(name);
            WriteValue(writer, item, valueType, options, depth + 1);
        });

        writer.WriteEndObject();
    }

    // The name of a key of a dictionary: a string, a number, an enum, a GUID...
    private static String KeyName(Object? key)
    {
        if (key == null)
            throw new JsonException("The dictionary has a key that is null.");

        if (key is String)
            return (String)key;

        Type t = Type.GetType(key);

        if (t.IsEnum)
            return JsonValues.EnumName(key);

        if (key is DateTime)
            return JsonDates.Format((DateTime)key);

        return Utilities.ObjectUtility.ToString(key);
    }

    private static Void WriteNullable(Utf8JsonWriter writer, Object value, Type type, JsonSerializerOptions options, Int32 depth)
    {
        Boolean has = (Boolean)type.GetProperty("HasValue").GetValue(value);

        if (!has)
        {
            writer.WriteNullValue();
            return;
        }

        Object? inner = type.GetProperty("Value").GetValue(value);
        WriteValue(writer, inner, typeof(Object), options, depth + 1);
    }

    private static Boolean IsDefault(Object? v)
    {
        if (v == null)
            return true;

        if (v is Boolean)
            return !(Boolean)v;

        if (v is Int32)
            return (Int32)v == 0;

        if (v is Int64)
            return (Int64)v == 0;

        if (v is Double)
            return (Double)v == 0;

        if (v is Single)
            return (Single)v == 0;

        if (v is Decimal)
            return (Decimal)v == 0;

        if (v is UInt8)
            return (UInt8)v == 0;

        if (v is Int16)
            return (Int16)v == 0;

        if (v is UInt16)
            return (UInt16)v == 0;

        if (v is UInt32)
            return (UInt32)v == 0;

        if (v is UInt64)
            return (UInt64)v == 0;

        if (v is Int8)
            return (Int8)v == 0;

        if (v is Char)
            return (Char)v == '\0';

        return false;
    }

    private static Void WriteObject(Utf8JsonWriter writer, Object value, Type type, JsonSerializerOptions options, Int32 depth, Type? declared, Int32 id)
    {
        JsonTypeInfo info = InfoOf(type, options);
        writer.WriteStartObject();

        if (id > 0)
            writer.WriteString("$id", id.ToString());

        // The type is one of the derived types of its base: its discriminator is the first property.
        JsonPolyInfo? poly;
        JsonDerived? derived = JsonPoly.ForWrite(declared, type, out poly);
        if (derived != null)
        {
            writer.WritePropertyName(poly.PropertyName);

            if (derived.Discriminator is String)
                writer.WriteStringValue((String)derived.Discriminator);
            else
                writer.WriteNumberValue((Int32)derived.Discriminator);
        }

        for (Int32 k = 0; k < info.Members.Count; k++)
        {
            JsonMember m = info.Members[k];

            if (m.Ignore || !m.CanRead || m.Condition == JsonIgnoreCondition.Always)
                continue;

            if (options.IgnoreReadOnlyProperties && !m.CanWrite)
                continue;

            Object? v = m.Get(value);

            if (m.Condition == JsonIgnoreCondition.WhenWritingNull && v == null)
                continue;

            if (m.Condition == JsonIgnoreCondition.WhenWritingDefault && IsDefault(v))
                continue;

            writer.WritePropertyName(m.Name);

            if (m.Converter != null && v != null)
                m.Converter.WriteObject(writer, v, options);
            else
                WriteValue(writer, v, m.MemberType, options, depth + 1);
        }

        writer.WriteEndObject();
    }

    // ---- Reading

    private static JsonException __Cannot(Type target, String path, String why)
    {
        return new JsonException("The JSON value could not be converted to " + target.FullName + ". Path: " + path + (why.Length > 0 ? " | " + why : "") + ".", path, null, null);
    }

    public static Object? Read(JsonElement e, Type target, JsonSerializerOptions options, String path)
    {
        // A ReferenceHandler: the objects that are read are kept by a copy of the options (the options of the program are not changed).
        if (options.ReferenceHandler != null && options.State == null && path == "$")
            options = options.WithState();

        JsonConverter? converter = ConverterOf(target, options);

        if (converter != null)
            return ReadWithConverter(converter, e, target, options);

        Int32 kind = JsonValues.KindOf(target);

        if (e.ValueKind == JsonValueKind.Null)
        {
            if (__IsValueKind(target, kind))
                throw __Cannot(target, path, "null is not a value of the type");

            if (kind == JsonKinds.ElementKind)
                return (Object)e;

            // A Nullable that has no value is a box of a struct of zeros.
            if (kind == JsonKinds.NullableKind)
                return Internal.Reflection_NewObject(target);

            return null;
        }

        // A reference to an object that was read ({"$ref":"1"}).
        JsonReferenceState? state = options.State;
        if (state != null && options.ReferenceHandler.Mode == 1 && e.ValueKind == JsonValueKind.Object)
        {
            JsonElement reference;
            if (e.TryGetProperty("$ref", out reference))
            {
                Object? found;
                if (!state.Read.TryGetValue(reference.GetString(), out found))
                    throw new JsonException("Reference '" + reference.GetString() + "' was not found. Path: " + path);

                return found;
            }
        }

        // The type has derived types: the discriminator of the object tells which one it is.
        if (kind == JsonKinds.ObjectKind && e.ValueKind == JsonValueKind.Object)
        {
            Type derived = __ResolveDerived(e, target, path);
            if (!derived.Equals(target))
            {
                target = derived;
                kind = JsonValues.KindOf(target);
            }
        }

        return ReadKind(e, target, kind, options, path);
    }

    // The derived type that the discriminator of the object names (the type itself when it has no derived types, or the object has no discriminator).
    private static Type __ResolveDerived(JsonElement e, Type target, String path)
    {
        JsonPolyInfo? info = JsonPoly.Of(target);
        if (info == null)
            return target;

        JsonElement d;
        if (!e.TryGetProperty(info.PropertyName, out d))
            return target;

        Object key;
        String text;
        if (d.ValueKind == JsonValueKind.String)
        {
            text = d.GetString();
            key = text;
        }
        else if (d.ValueKind == JsonValueKind.Number)
        {
            Int32 number = d.GetInt32();
            text = number.ToString();
            key = number;
        }
        else
        {
            throw __Cannot(target, path, "the type discriminator is not a string or a number");
        }

        JsonDerived? entry = info.FindByDiscriminator(key);
        if (entry == null)
        {
            if (info.IgnoreUnrecognized)
                return target;

            throw new JsonException("Read unrecognized type discriminator id '" + text + "'. Path: " + path, path, null, null);
        }

        return entry.Derived;
    }

    // The value of $values of a list that has an id, and the id.
    private static JsonElement __Unwrap(JsonElement e, JsonSerializerOptions options, out String? id)
    {
        id = null;

        if (options.State != null && e.ValueKind == JsonValueKind.Object)
        {
            JsonElement values;
            if (e.TryGetProperty("$values", out values))
            {
                JsonElement ident;
                if (e.TryGetProperty("$id", out ident))
                    id = ident.GetString();

                return values;
            }
        }

        return e;
    }

    // The object that has the id ($id) is known to the references that come after.
    private static Void __Register(JsonElement e, Object obj, JsonSerializerOptions options)
    {
        if (options.State == null || e.ValueKind != JsonValueKind.Object)
            return;

        JsonElement ident;
        if (e.TryGetProperty("$id", out ident))
            options.State.Read[ident.GetString()] = obj;
    }

    // The values of the types that have no null: the numbers, the Boolean, the Char, the dates, the GUIDs, the enums, the structs of the user.
    private static Boolean __IsValueKind(Type target, Int32 kind)
    {
        if (kind == JsonKinds.BooleanKind || kind == JsonKinds.IntegerKind || kind == JsonKinds.FloatingKind || kind == JsonKinds.DecimalKind
                || kind == JsonKinds.CharKind || kind == JsonKinds.DateTimeKind || kind == JsonKinds.GuidKind || kind == JsonKinds.EnumKind)
            return true;

        return kind == JsonKinds.ObjectKind && target.IsStruct;
    }

    private static Object? ReadWithConverter(JsonConverter converter, JsonElement e, Type target, JsonSerializerOptions options)
    {
        Utf8JsonReader reader = new Utf8JsonReader(e.GetRawText());
        reader.Read();
        return converter.ReadObject(reader, target, options);
    }

    private static Object? ReadKind(JsonElement e, Type target, Int32 kind, JsonSerializerOptions options, String path)
    {
        switch (kind)
        {
            case 1:
                if (e.ValueKind == JsonValueKind.True)
                    return (Object)true;

                if (e.ValueKind == JsonValueKind.False)
                    return (Object)false;

                throw __Cannot(target, path, "");

            case 2:
                if (e.ValueKind != JsonValueKind.String)
                    throw __Cannot(target, path, "");

                return e.GetString();

            case 3:
            case 4:
            case 16:
                return ReadNumber(e, target, options, path);

            case 5:
            {
                String s = e.ValueKind == JsonValueKind.String ? e.GetString() : "";

                if (s.Length != 1)
                    throw __Cannot(target, path, "");

                return (Object)s[0];
            }

            case 6:
            {
                DateTime d;

                if (e.ValueKind != JsonValueKind.String || !e.TryGetDateTime(out d))
                    throw __Cannot(target, path, "");

                return (Object)d;
            }

            case 7:
            {
                Guid g;

                if (e.ValueKind != JsonValueKind.String || !e.TryGetGuid(out g))
                    throw __Cannot(target, path, "");

                return (Object)g;
            }

            case 8:
                return ReadEnum(e, target, path);

            case 9:
                return ReadArray(e, target, options, path);

            case 10:
                return ReadCollection(e, target, options, path);

            case 11:
                return ReadDictionary(e, target, options, path);

            case 12:
                return (Object)e;

            case 13:
                return JsonNode.FromElement(e);

            case 14:
                return ReadAny(e);

            case 15:
                return ReadNullable(e, target, options, path);

            case 17:
                if (e.ValueKind != JsonValueKind.String)
                    throw __Cannot(target, path, "");

                return e.GetBytesFromBase64();

            default:
                return ReadObject(e, target, options, path);
        }
    }

    // The Nullable that has the value (the box of the struct of the zeros, its two fields are set).
    private static Object ReadNullable(JsonElement e, Type target, JsonSerializerOptions options, String path)
    {
        Type inner = target.GetProperty("Value").PropertyType;
        Object? value = Read(e, inner, options, path);
        Object box = Internal.Reflection_NewObject(target);
        target.GetField("__hasValue").SetValue(box, (Object)true);
        target.GetField("__value").SetValue(box, value);
        return box;
    }

    // A value of the type Object is the element (as in .NET): the JSON that it is.
    private static Object? ReadAny(JsonElement e)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.String:
                return e.GetString();

            case JsonValueKind.True:
                return (Object)true;

            case JsonValueKind.False:
                return (Object)false;

            case JsonValueKind.Null:
                return null;

            default:
                return (Object)e;
        }
    }

    private static Object ReadNumber(JsonElement e, Type target, JsonSerializerOptions options, String path)
    {
        String text;

        if (e.ValueKind == JsonValueKind.Number)
        {
            text = e.GetRawText();
        }
        else if (e.ValueKind == JsonValueKind.String && options.Has(JsonNumberHandling.AllowReadingFromString))
        {
            text = e.GetString();
        }
        else if (e.ValueKind == JsonValueKind.String && options.Has(JsonNumberHandling.AllowNamedFloatingPointLiterals)
                    && (e.GetString() == "NaN" || e.GetString() == "Infinity" || e.GetString() == "-Infinity"))
        {
            String named = e.GetString();
            Double d = named == "NaN" ? Double.NaN : (named == "Infinity" ? Double.PositiveInfinity : Double.NegativeInfinity);
            return target.FullName == "Single" ? (Object)(Single)d : (Object)d;
        }
        else
        {
            throw __Cannot(target, path, "");
        }

        Object? n = JsonValues.NumberOf(target.FullName, text);

        if (n == null)
            throw __Cannot(target, path, "");

        return n;
    }

    private static Object ReadEnum(JsonElement e, Type target, String path)
    {
        if (e.ValueKind == JsonValueKind.Number)
        {
            Int64 number;

            if (!e.TryGetInt64(out number))
                throw __Cannot(target, path, "");

            return JsonValues.EnumFromNumber(target, number);
        }

        // An enum is a number, unless the options have JsonStringEnumConverter; a name is read when it is one, as .NET does not.
        if (e.ValueKind == JsonValueKind.String)
        {
            Object? named = JsonValues.EnumFromName(target, e.GetString());

            if (named != null)
                return named;
        }

        throw __Cannot(target, path, "");
    }

    private static Object ReadArray(JsonElement e, Type target, JsonSerializerOptions options, String path)
    {
        String? listId;
        e = __Unwrap(e, options, out listId);

        if (e.ValueKind != JsonValueKind.Array)
            throw __Cannot(target, path, "");

        Type element = target.GetElementType();
        Int32 count = e.GetArrayLength();
        Array array = Array.CreateInstance(target, count);

        for (Int32 k = 0; k < count; k++)
            array.SetValue(Read(e[k], element, options, path + "[" + k + "]"), k);

        if (listId != null)
            options.State.Read[listId] = array;

        return array;
    }

    // A new object of the type: the constructor that has no parameters.
    private static Object Make(Type type, String path)
    {
        if (type.IsAbstract || type.IsInterface)
            throw new NotSupportedException("The type " + type.FullName + " is abstract or an interface: it cannot be made (" + path + "); give it derived types (JsonDerivedType).");

        Array<Method> methods = type.GetMethods();

        for (Int32 k = 0; k < methods.Length; k++)
        {
            if (methods[k].IsConstructor && methods[k].IsPublic && methods[k].GetParameters().Length == 0)
                return type.IsClass ? methods[k].NewInstance(new Object?[0]) : Internal.Reflection_NewObject(type);
        }

        if (type.IsStruct)
            return Internal.Reflection_NewObject(type);

        throw new NotSupportedException("The type " + type.FullName + " has no public constructor without parameters (" + path + ").");
    }

    private static Object ReadCollection(JsonElement e, Type target, JsonSerializerOptions options, String path)
    {
        String? listId;
        e = __Unwrap(e, options, out listId);

        if (e.ValueKind != JsonValueKind.Array)
            throw __Cannot(target, path, "");

        Method? add = JsonValues.FindMethod(target, "Add", 1);

        if (add == null)
            add = JsonValues.FindMethod(target, "Enqueue", 1);

        if (add == null)
            add = JsonValues.FindMethod(target, "Push", 1);

        Type element = add.GetParameters()[0].ParameterType;
        Object collection = Make(target, path);
        Int32 index = 0;

        if (listId != null)
            options.State.Read[listId] = collection;

        foreach (JsonElement item in e.EnumerateArray())
        {
            add.Invoke(collection, new Object?[] { Read(item, element, options, path + "[" + index + "]") });
            index++;
        }

        return collection;
    }

    private static Object ReadDictionary(JsonElement e, Type target, JsonSerializerOptions options, String path)
    {
        if (e.ValueKind != JsonValueKind.Object)
            throw __Cannot(target, path, "");

        Method add = JsonValues.FindMethod(target, "Add", 2);
        Array<Parameter> ps = add.GetParameters();
        Type keyType = ps[0].ParameterType;
        Type valueType = ps[1].ParameterType;
        Object dictionary = Make(target, path);
        __Register(e, dictionary, options);

        foreach (JsonProperty p in e.EnumerateObject())
        {
            if (options.State != null && p.Name == "$id")
                continue;

            Object key = ReadKey(p.Name, keyType, path);
            add.Invoke(dictionary, new Object?[] { key, Read(p.Value, valueType, options, path + "." + p.Name) });
        }

        return dictionary;
    }

    private static Object ReadKey(String name, Type keyType, String path)
    {
        Int32 kind = JsonValues.KindOf(keyType);

        if (kind == JsonKinds.StringKind || kind == JsonKinds.AnyKind)
            return name;

        if (kind == JsonKinds.IntegerKind || kind == JsonKinds.FloatingKind || kind == JsonKinds.DecimalKind)
        {
            Object? n = JsonValues.NumberOf(keyType.FullName, name);

            if (n == null)
                throw __Cannot(keyType, path, "the key '" + name + "' is not a number");

            return n;
        }

        if (kind == JsonKinds.EnumKind)
        {
            Object? named = JsonValues.EnumFromName(keyType, name);

            if (named == null)
                throw __Cannot(keyType, path, "the key '" + name + "' is not a name of the enum");

            return named;
        }

        if (kind == JsonKinds.GuidKind)
        {
            Guid g;

            if (!Guid.TryParse(name, out g))
                throw __Cannot(keyType, path, "the key '" + name + "' is not a GUID");

            return (Object)g;
        }

        throw new NotSupportedException("The type " + keyType.FullName + " is not supported as the key of a dictionary.");
    }

    private static JsonMember? FindMember(JsonTypeInfo info, String name, Boolean insensitive)
    {
        for (Int32 k = 0; k < info.Members.Count; k++)
        {
            JsonMember m = info.Members[k];

            if (m.Name == name || (insensitive && m.Name.ToLower() == name.ToLower()))
                return m;
        }

        return null;
    }

    private static Object ReadObject(JsonElement e, Type target, JsonSerializerOptions options, String path)
    {
        if (e.ValueKind != JsonValueKind.Object)
            throw __Cannot(target, path, "");

        JsonTypeInfo info = InfoOf(target, options);
        Object obj = Make(target, path);
        __Register(e, obj, options);

        foreach (JsonProperty p in e.EnumerateObject())
        {
            JsonMember? m = FindMember(info, p.Name, options.PropertyNameCaseInsensitive);

            // The properties that the type has not (or that it does not read) are skipped.
            if (m == null || m.Ignore || !m.CanWrite || m.Condition == JsonIgnoreCondition.Always)
                continue;

            String memberPath = path + "." + m.Name;
            Object? value;

            if (m.Converter != null)
                value = ReadWithConverter(m.Converter, p.Value, m.MemberType, options);
            else
                value = Read(p.Value, m.MemberType, options, memberPath);

            m.Set(obj, value);
        }

        return obj;
    }
}
