/*
 *  System.dll
 *
 *  The polymorphism of the serializer (JsonDerivedType, JsonPolymorphic), the references (ReferenceHandler.Preserve and IgnoreCycles) and the
 *  reading of a long array of JSON item by item from a stream (JsonSerializer.DeserializeAsyncEnumerable).
 */

namespace Text.Json;

using Collections;
using IO;
using Reflection;
using Text;
using Threading;
using Threading.Tasks;

////////// ////////// ////////// ////////// //////////

// A derived type of a type that is written with a discriminator: [JsonDerivedType(typeof(Dog), "dog")] on Animal. The discriminator is a string or a
// number; a derived type that has none is written without it (and cannot be read back).
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface, AllowMultiple = true, Inherited = false)]
public class JsonDerivedTypeAttribute : Attribute
{
    public JsonDerivedTypeAttribute(Type derivedType)
    {
        DerivedType = derivedType;
        TypeDiscriminator = null;
    }

    public JsonDerivedTypeAttribute(Type derivedType, String typeDiscriminator)
    {
        DerivedType = derivedType;
        TypeDiscriminator = typeDiscriminator;
    }

    public JsonDerivedTypeAttribute(Type derivedType, Int32 typeDiscriminator)
    {
        DerivedType = derivedType;
        TypeDiscriminator = typeDiscriminator;
    }

    public Type DerivedType { get; set; }

    // The String or the Int32 (boxed), or null.
    public Object? TypeDiscriminator { get; set; }
}

// What a type that has derived types does with what it does not know.
public enum JsonUnknownDerivedTypeHandling : Int32
{
    FailSerialization = 0,
    FallBackToBaseType = 1,
    FallBackToNearestAncestor = 2,
}

// The settings of the polymorphism of a type: the name of the property of the discriminator ("$type"), what is done with an object of a type that
// is not listed, and with a discriminator that is not known.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface, Inherited = false)]
public class JsonPolymorphicAttribute : Attribute
{
    public JsonPolymorphicAttribute() { }

    public String? TypeDiscriminatorPropertyName { get; set; }

    public Boolean IgnoreUnrecognizedTypeDiscriminators { get; set; }

    public JsonUnknownDerivedTypeHandling UnknownDerivedTypeHandling { get; set; }
}

////////// ////////// ////////// ////////// //////////

internal class JsonDerived
{
    public Type Derived;
    public Object? Discriminator;       // String, Int32 or null.
}

internal class JsonPolyInfo
{
    public String PropertyName = "$type";
    public Boolean IgnoreUnrecognized;
    public Int32 Unknown;
    public List<JsonDerived> Derived = new List<JsonDerived>();

    public JsonDerived? FindByType(Type t)
    {
        for (Int32 k = 0; k < Derived.Count; k++)
        {
            if (Derived[k].Derived.Equals(t))
                return Derived[k];
        }

        return null;
    }

    public JsonDerived? FindByDiscriminator(Object discriminator)
    {
        for (Int32 k = 0; k < Derived.Count; k++)
        {
            Object? d = Derived[k].Discriminator;
            if (d == null)
                continue;

            if (d is String && discriminator is String && (String)d == (String)discriminator)
                return Derived[k];

            if (d is Int32 && discriminator is Int32 && (Int32)d == (Int32)discriminator)
                return Derived[k];
        }

        return null;
    }
}

internal static class JsonPoly
{
    private static Dictionary<String, JsonPolyInfo?>? __cache;

    // The derived types of a type (they are kept by the name of the type); null when it has none.
    public static JsonPolyInfo? Of(Type? t)
    {
        if (t == null || t.NameInAssembly == "Object")
            return null;

        lock (typeof(JsonPoly))
        {
            if (__cache == null)
                __cache = new Dictionary<String, JsonPolyInfo?>();

            JsonPolyInfo? known;
            if (__cache.TryGetValue(t.NameInAssembly, out known))
                return known;

            known = __Make(t);
            __cache[t.NameInAssembly] = known;
            return known;
        }
    }

    private static JsonPolyInfo? __Make(Type t)
    {
        Array<Attribute> attributes = t.GetAttributes(typeof(JsonDerivedTypeAttribute));
        if (attributes.Length == 0)
            return null;

        JsonPolyInfo info = new JsonPolyInfo();
        Array<Attribute> settings = t.GetAttributes(typeof(JsonPolymorphicAttribute));
        if (settings.Length > 0)
        {
            JsonPolymorphicAttribute s = (JsonPolymorphicAttribute)settings[0];
            if (s.TypeDiscriminatorPropertyName != null)
                info.PropertyName = s.TypeDiscriminatorPropertyName;

            info.IgnoreUnrecognized = s.IgnoreUnrecognizedTypeDiscriminators;
            info.Unknown = (Int32)s.UnknownDerivedTypeHandling;
        }

        for (Int32 k = 0; k < attributes.Length; k++)
        {
            JsonDerivedTypeAttribute a = (JsonDerivedTypeAttribute)attributes[k];

            JsonDerived d = new JsonDerived();
            d.Derived = a.DerivedType;
            d.Discriminator = a.TypeDiscriminator;
            info.Derived.Add(d);
        }

        return info;
    }

    // The discriminator that an object of the runtime type is written with: the type that is declared is looked at first, then the base classes of the
    // runtime type. Null: no discriminator. A runtime type that the declared type does not list is an error (unless the type falls back).
    public static JsonDerived? ForWrite(Type? declared, Type runtime, out JsonPolyInfo? found)
    {
        found = null;

        // The types to look at: the declared one, then the bases of the runtime type.
        List<Type> candidates = new List<Type>();
        if (declared != null)
            candidates.Add(declared);

        for (Type? b = runtime; b != null && b.NameInAssembly != "Object" && b.NameInAssembly != "ValueType"; b = b.BaseType)
        {
            Boolean listed = false;
            for (Int32 k = 0; k < candidates.Count; k++)
                listed = listed || candidates[k].Equals(b);

            if (!listed)
                candidates.Add(b);
        }

        for (Int32 k = 0; k < candidates.Count; k++)
        {
            JsonPolyInfo? info = Of(candidates[k]);
            if (info == null)
                continue;

            JsonDerived? entry = info.FindByType(runtime);
            if (entry != null)
            {
                found = info;
                return entry.Discriminator == null? null : entry;
            }

            // The declared type lists derived types, and the object is of another one.
            if (candidates[k].Equals(declared) && !runtime.Equals(declared) && info.Unknown == 0)
                throw new NotSupportedException("The runtime type " + runtime.NameInAssembly + " is not supported polymorphically: it is not a derived type of " + declared.NameInAssembly + " that is listed.");
        }

        return null;
    }
}

////////// ////////// ////////// ////////// //////////

// What is done with the objects that are reached again: Preserve writes $id and $ref (the object is written once), IgnoreCycles writes null for an object that
// holds itself.
public sealed class ReferenceHandler
{
    private ReferenceHandler(Int32 mode)
    {
        __mode = mode;
    }

    public static ReferenceHandler Preserve => new ReferenceHandler(1);

    public static ReferenceHandler IgnoreCycles => new ReferenceHandler(2);

    internal Int32 Mode => __mode;

    private Int32 __mode;
}

// The objects by their identity.
internal class JsonReferenceComparer : IEqualityComparer<Object>
{
    public Boolean Equals(Object x, Object y) => Internal.Object_ReferenceEquals(x, y);

    public Int32 GetHashCode(Object obj) => Internal.Object_GetHashCode(obj);
}

// What a serialization knows of the objects it met: the objects that are being written (IgnoreCycles), the ids (Preserve), the objects that were read.
internal class JsonReferenceState
{
    public List<Object> Stack = new List<Object>();
    public Dictionary<Object, Int32> Ids = new Dictionary<Object, Int32>(new JsonReferenceComparer());
    public Dictionary<String, Object> Read = new Dictionary<String, Object>();
    public Int32 Next;

    public Boolean OnStack(Object value)
    {
        for (Int32 k = 0; k < Stack.Count; k++)
        {
            if (Internal.Object_ReferenceEquals(Stack[k], value))
                return true;
        }

        return false;
    }
}

////////// ////////// ////////// ////////// //////////

// The text of a stream, and its writing: the awaits are here (a generic method cannot await).
internal static class JsonStreams
{
    public static Task<String> ReadTextAsync(Stream stream, CancellationToken token)
    {
        MemoryStream bytes = new MemoryStream();
        UInt8[] buffer = new UInt8[8192];

        for (;;)
        {
            Int32 n = await stream.ReadAsync(buffer, 0, buffer.Length, token);
            if (n <= 0)
                break;

            bytes.Write(buffer, 0, n);
        }

        UInt8[] all = bytes.ToArray();
        return Encoding.UTF8.GetString(all, 0, all.Length);
    }

    public static Task WriteTextAsync(Stream stream, String text, CancellationToken token)
    {
        UInt8[] bytes = Encoding.UTF8.GetBytes(text);
        await stream.WriteAsync(bytes, 0, bytes.Length, token);
        await stream.FlushAsync();
    }

    public static Task<Object?> ReadAsync(Stream stream, Type type, JsonSerializerOptions? options, CancellationToken token)
    {
        String text = await ReadTextAsync(stream, token);
        return JsonEngine.FromText(text, type, options);
    }
}

// Reads the items of a JSON array from a stream one by one: the text is read in chunks, and an item is given as soon as it is whole.
internal class JsonArrayReader
{
    private Stream __stream;
    private Type __type;
    private JsonSerializerOptions? __options;
    private CancellationToken __token;

    private String __text = "";
    private Int32 __at;
    private UInt8[] __rest = new UInt8[0];
    private Boolean __eof;
    private Boolean __finished;
    private Boolean __started;
    private Object? __current;

    // The scanner: 0 before the array, 1 between the items, 2 in an item that is not a string, an object or an array, 3 in an object or an array,
    // 4 in a string that is an item.
    private Int32 __state;
    private Int32 __nest;
    private Boolean __inString;
    private Boolean __escaped;
    private Int32 __from;

    public JsonArrayReader(Stream stream, Type type, JsonSerializerOptions? options, CancellationToken token)
    {
        __stream = stream;
        __type = type;
        __options = options;
        __token = token;
    }

    public Object? Current => __current;

    // Goes to the next item: false at the end of the array.
    public Task<Boolean> MoveNextAsync()
    {
        __token.ThrowIfCancellationRequested();

        if (__finished)
            return false;

        for (;;)
        {
            String? item = __Scan();
            if (item != null)
            {
                __current = JsonEngine.FromText(item, __type, __options);
                return true;
            }

            if (__finished)
                return false;

            if (__eof)
                throw new JsonException("The JSON array is not complete: the stream ended.");

            await __ReadChunk();
        }
    }

    private Task __ReadChunk()
    {
        UInt8[] chunk = new UInt8[4096];
        Int32 n = await __stream.ReadAsync(chunk, 0, chunk.Length, __token);

        if (n <= 0)
        {
            __eof = true;
            return;
        }

        UInt8[] data = new UInt8[__rest.Length + n];
        for (Int32 k = 0; k < __rest.Length; k++)
            data[k] = __rest[k];

        for (Int32 k = 0; k < n; k++)
            data[__rest.Length + k] = chunk[k];

        // A character of UTF-8 that is not whole waits for the next bytes.
        Int32 keep = 0;
        for (Int32 back = 1; back <= 3 && back <= data.Length; back++)
        {
            Int32 b = (Int32)data[data.Length - back];
            if (b >= 128 && b < 192)
                continue;

            Int32 length = b >= 240? 4 : (b >= 224? 3 : (b >= 192? 2 : 1));
            keep = back < length? back : 0;
            break;
        }

        Int32 whole = data.Length - keep;
        __rest = new UInt8[keep];
        for (Int32 k = 0; k < keep; k++)
            __rest[k] = data[whole + k];

        Int32 start = 0;
        if (!__started)
        {
            __started = true;
            if (whole >= 3 && data[0] == 239 && data[1] == 187 && data[2] == 191)
                start = 3;
        }

        __text = __text + Encoding.UTF8.GetString(data, start, whole - start);
    }

    // Looks for the end of the next item in the text that was read: its text, or null when more text is needed (or the array ended: __finished).
    private String? __Scan()
    {
        while (__at < __text.Length)
        {
            Char c = __text[__at];

            if (__state == 0)
            {
                if (c == '[')
                    __state = 1;
                else if (c != ' ' && c != '\t' && c != '\r' && c != '\n')
                    throw new JsonException("The JSON is not an array.");

                __at++;
            }
            else if (__state == 1)
            {
                if (c == ',' || c == ' ' || c == '\t' || c == '\r' || c == '\n')
                {
                    __at++;
                }
                else if (c == ']')
                {
                    __finished = true;
                    __at++;
                    return null;
                }
                else
                {
                    __from = __at;
                    __nest = 0;
                    __inString = false;
                    __escaped = false;

                    if (c == '{' || c == '[')
                    {
                        __state = 3;
                        __nest = 1;
                    }
                    else if (c == '"')
                    {
                        __state = 4;
                    }
                    else
                    {
                        __state = 2;
                    }

                    __at++;
                }
            }
            else if (__state == 2)
            {
                // A number or a literal: it ends before a comma, a bracket or a space.
                if (c == ',' || c == ']' || c == ' ' || c == '\t' || c == '\r' || c == '\n')
                    return __Take(__at);

                __at++;
            }
            else if (__state == 4)
            {
                if (__escaped)
                    __escaped = false;
                else if (c == '\\')
                    __escaped = true;
                else if (c == '"')
                {
                    __at++;
                    return __Take(__at);
                }

                __at++;
            }
            else
            {
                if (__inString)
                {
                    if (__escaped)
                        __escaped = false;
                    else if (c == '\\')
                        __escaped = true;
                    else if (c == '"')
                        __inString = false;
                }
                else if (c == '"')
                {
                    __inString = true;
                }
                else if (c == '{' || c == '[')
                {
                    __nest++;
                }
                else if (c == '}' || c == ']')
                {
                    __nest--;
                    if (__nest == 0)
                    {
                        __at++;
                        return __Take(__at);
                    }
                }

                __at++;
            }
        }

        // A number at the end of the text may go on: it is whole only when the stream ended.
        if (__state == 2 && __eof)
            return __Take(__at);

        return null;
    }

    // The item from __from to the end; the text before the end is dropped.
    private String __Take(Int32 end)
    {
        String item = __text.Substring(__from, end - __from);
        __text = __text.Substring(end);
        __at = 0;
        __state = 1;
        return item;
    }
}

internal class JsonAsyncEnumerable<T> : IAsyncEnumerable<T>
{
    private Stream __stream;
    private JsonSerializerOptions? __options;
    private CancellationToken __token;

    public JsonAsyncEnumerable(Stream stream, JsonSerializerOptions? options, CancellationToken token)
    {
        __stream = stream;
        __options = options;
        __token = token;
    }

    public IAsyncEnumerator<T> GetAsyncEnumerator() => new JsonAsyncEnumerator<T>(new JsonArrayReader(__stream, typeof(T), __options, __token));
}

internal class JsonAsyncEnumerator<T> : IAsyncEnumerator<T>
{
    private JsonArrayReader __reader;

    public JsonAsyncEnumerator(JsonArrayReader reader)
    {
        __reader = reader;
    }

    public T Current => (T)__reader.Current;

    public Task<Boolean> MoveNextAsync() => __reader.MoveNextAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}

internal class JsonAsyncCompletion<T>
{
    // The task of a result that is made when another task has ended (a generic method cannot await).
    public static Task<T> Of(Task<Object?> task)
    {
        TaskCompletionSource<T> source = new TaskCompletionSource<T>();
        task.ContinueWith(done => Complete(source, done));
        return source.Task;
    }

    private static Void Complete(TaskCompletionSource<T> source, Task<Object?> done)
    {
        if (done.IsFaulted)
            source.TrySetException(done.Exception.InnerExceptions[0]);
        else if (done.IsCanceled)
            source.TrySetCanceled();
        else
            source.TrySetResult((T)done.Result);
    }
}
