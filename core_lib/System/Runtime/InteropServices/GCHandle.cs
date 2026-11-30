/*
 *  System.dll
 *
 *  GCHandle: a handle that keeps an object alive (Normal), lets it be collected (Weak), or gives the address of its data (Pinned).
 *
 *  The collector does not move the objects: a pinned object is where it is, so Pinned only keeps the object alive and gives the address of
 *  its data (a string, an array of numbers or of Char/Boolean).
 */

using Collections;

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

public enum GCHandleType : Int32
{
    Weak = 0,
    WeakTrackResurrection = 1,
    Normal = 2,
    Pinned = 3,
}

////////// ////////// ////////// ////////// //////////

// The handle is a number (ToPtr/FromPtr): the table of the handles holds the objects, so that the collector finds them.
public struct GCHandle
{
    private GCHandle(Int64 handle)
    {
        __handle = handle;
    }

    // A handle for the object. Normal keeps it alive, Weak does not, Pinned keeps it alive and AddrOfPinnedObject gives the address of its data
    // (a string, or an array of numbers, Char, Boolean: else an ArgumentException).
    public static GCHandle Alloc(Object? value) => Alloc(value, GCHandleType.Normal);

    public static GCHandle Alloc(Object? value, GCHandleType type)
    {
        Int32 kind = (Int32)type;
        if (kind < 0 || kind > 3)
            throw new ArgumentException("the type of the handle is not known");

        if (kind == 3 && value != null && !__IsBlittable(value))
            throw new ArgumentException("the object has no data that can be pinned: it is a string or an array of numbers");

        lock (__lock)
        {
            if (__entries == null)
                __entries = new List<GCHandleEntry?>();

            GCHandleEntry entry = new GCHandleEntry(value, kind);
            Int32 index;

            if (__free != null && __free.Count > 0)
            {
                index = __free[__free.Count - 1];
                __free.RemoveAt(__free.Count - 1);
                __entries[index] = entry;
            }
            else
            {
                index = __entries.Count;
                __entries.Add(entry);
            }

            return new GCHandle((Int64)index + 1);
        }
    }

    // A handle of the number that ToPtr gave.
    public static GCHandle FromPtr(Ptr value)
    {
        GCHandle handle = new GCHandle(value.ToInt64());
        handle.__Entry();
        return handle;
    }

    // The number of the handle (it is not an address): a native program can keep it and give it back.
    public Ptr ToPtr() => Ptr.FromInt64(__handle);

    public Boolean IsAllocated
    {
        get
        {
            lock (__lock)
            {
                if (__entries == null || __handle <= 0 || __handle > (Int64)__entries.Count)
                    return false;

                return __entries[(Int32)(__handle - 1)] != null;
            }
        }
    }

    // The object; it is null when the handle is weak and the object was collected.
    public Object? Target
    {
        get => __Entry().Target;
        set => __Entry().Target = value;
    }

    // The address of the first byte of the data of a pinned string (the first Char) or array (the first item).
    public Ptr AddrOfPinnedObject()
    {
        GCHandleEntry entry = __Entry();
        if (entry.Kind != 3)
            throw new InvalidOperationException("the handle is not a pinned one");

        Object? target = entry.Target;
        if (target == null)
            return Ptr.Null;

        return __AddressOf(target);
    }

    // The handle is given back: the object can be collected.
    public Void Free()
    {
        __Entry();

        lock (__lock)
        {
            Int32 index = (Int32)(__handle - 1);
            __entries[index] = null;

            if (__free == null)
                __free = new List<Int32>();

            __free.Add(index);
        }
    }

    public Boolean Equals(GCHandle other) => __handle == other.__handle;

    public Boolean Equals(Object? obj) => obj is GCHandle && __handle == ((GCHandle)obj).__handle;

    public Int32 GetHashCode() => __handle.GetHashCode();

    public static Boolean operator ==(GCHandle left, GCHandle right) => left.__handle == right.__handle;

    public static Boolean operator !=(GCHandle left, GCHandle right) => left.__handle != right.__handle;

    public String ToString() => "GCHandle " + __handle.ToString();

    private GCHandleEntry __Entry()
    {
        lock (__lock)
        {
            if (__entries == null || __handle <= 0 || __handle > (Int64)__entries.Count)
                throw new InvalidOperationException("the handle is not allocated");

            GCHandleEntry? entry = __entries[(Int32)(__handle - 1)];
            if (entry == null)
                throw new InvalidOperationException("the handle is not allocated");

            return entry;
        }
    }

    private static Boolean __IsBlittable(Object value)
    {
        return value is String || value is UInt8[] || value is Int8[] || value is Int16[] || value is UInt16[] || value is Int32[] || value is UInt32[]
            || value is Int64[] || value is UInt64[] || value is Single[] || value is Double[] || value is Char[] || value is Boolean[];
    }

    private static Ptr __AddressOf(Object value)
    {
        if (value is String)
            return Ptr.AddressOf((String)value, 0).ToPtr();

        if (value is UInt8[]) return __Address((UInt8[])value);
        if (value is Int8[]) return __Address((Int8[])value);
        if (value is Int16[]) return __Address((Int16[])value);
        if (value is UInt16[]) return __Address((UInt16[])value);
        if (value is Int32[]) return __Address((Int32[])value);
        if (value is UInt32[]) return __Address((UInt32[])value);
        if (value is Int64[]) return __Address((Int64[])value);
        if (value is UInt64[]) return __Address((UInt64[])value);
        if (value is Single[]) return __Address((Single[])value);
        if (value is Double[]) return __Address((Double[])value);
        if (value is Char[]) return __Address((Char[])value);
        if (value is Boolean[]) return __Address((Boolean[])value);

        throw new ArgumentException("the object has no data that can be pinned");
    }

    // The address of the item 0 (an empty array has the address where its first item would be).
    private static Ptr __Address<T>(T[] array) where T : unmanaged
    {
        if (array.Length == 0)
            return Ptr.Null;

        // The array does not move: its address is good while the handle keeps the array.
        return Ptr.FromInt64(Ptr.AddressOf<T>(array).ToInt64());
    }

    private Int64 __handle;

    private static Object __lock = new Object();

    private static List<GCHandleEntry?>? __entries;

    private static List<Int32>? __free;
}

////////// ////////// ////////// ////////// //////////

// What the table holds for a handle: the object (strong), or a weak reference to it.
internal class GCHandleEntry
{
    public GCHandleEntry(Object? target, Int32 kind)
    {
        Kind = kind;
        Target = target;
    }

    public Int32 Kind;

    private Object? __strong;

    private WeakReference? __weak;

    public Object? Target
    {
        get => Kind < 2? (__weak == null? null : __weak.Target) : __strong;
        set
        {
            if (Kind < 2)
                __weak = new WeakReference(value);
            else
                __strong = value;
        }
    }
}
