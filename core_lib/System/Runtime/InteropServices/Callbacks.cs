/*
 *  System.dll
 *
 *  Callbacks: a delegate becomes a function pointer of C (Marshal.GetFunctionPointerForDelegate), for the functions of the libraries
 *  that take a callback ([DllImport] declarations take it as a Ptr). The thunk (libffi closure, rtlib) packs the arguments of C into 8 byte
 *  slots and the engine runs __Dispatch(id, slots); slots[0] is the result.
 *
 *  The parameters and the result are numbers, Boolean, Char and Ptr (not strings, not structs by value). A callback must be called by the
 *  thread that is inside a call of C that the program made (a callback from another thread of C is not supported). The delegate is kept
 *  alive until FreeFunctionPointer.
 */

using Collections;
using Reflection;

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

public static class Callbacks
{
    // The registered adapters: id to the function that reads the slots, calls the delegate, and writes the result.
    private static Dictionary<Int32, Action<Ptr>>? __adapters;
    private static Dictionary<Int64, Int32>? __ids;
    private static Int32 __next = 1;

    private static Dictionary<Int32, Action<Ptr>> __Adapters()
    {
        if (__adapters == null)
        {
            __adapters = new Dictionary<Int32, Action<Ptr>>();
            __ids = new Dictionary<Int64, Int32>();
        }

        return __adapters;
    }

    // Runs by the engine when C calls a thunk.
    public static Void __Dispatch(Int32 id, Ptr slots)
    {
        Action<Ptr> adapter = default;
        if (__Adapters().TryGetValue(id, out adapter))
            adapter(slots);
    }

    // The letter of a type in the signature of a call (see docs/ffi.md).
    public static Char __Letter(Type type)
    {
        if (type == typeof(Int8)) return 'b';
        if (type == typeof(UInt8)) return 'B';
        if (type == typeof(Int16)) return 'h';
        if (type == typeof(UInt16)) return 'H';
        if (type == typeof(Int32)) return 'i';
        if (type == typeof(UInt32)) return 'I';
        if (type == typeof(Int64)) return 'l';
        if (type == typeof(UInt64)) return 'L';
        if (type == typeof(Single)) return 'f';
        if (type == typeof(Double)) return 'd';
        if (type == typeof(Boolean)) return 'z';
        if (type == typeof(Char)) return 'c';
        if (type == typeof(Ptr)) return 'p';

        throw new ArgumentException("the type " + type.FullName + " cannot be a parameter of a callback");
    }

    // Reads the argument of a slot as an object of the type.
    public static Object __Read(Ptr slots, Int32 index, Type type)
    {
        Ptr slot = slots + (Int64)(index * 8);

        if (type == typeof(Int8)) return ((Ptr<Int8>)slot).Value;
        if (type == typeof(UInt8)) return ((Ptr<UInt8>)slot).Value;
        if (type == typeof(Int16)) return ((Ptr<Int16>)slot).Value;
        if (type == typeof(UInt16)) return ((Ptr<UInt16>)slot).Value;
        if (type == typeof(Int32)) return ((Ptr<Int32>)slot).Value;
        if (type == typeof(UInt32)) return ((Ptr<UInt32>)slot).Value;
        if (type == typeof(Int64)) return ((Ptr<Int64>)slot).Value;
        if (type == typeof(UInt64)) return ((Ptr<UInt64>)slot).Value;
        if (type == typeof(Single)) return ((Ptr<Single>)slot).Value;
        if (type == typeof(Double)) return ((Ptr<Double>)slot).Value;
        if (type == typeof(Boolean)) return ((Ptr<UInt8>)slot).Value != 0;
        if (type == typeof(Char)) return (Char)((Ptr<UInt16>)slot).Value;

        return Ptr.FromInt64(((Ptr<Int64>)slot).Value);
    }

    // Writes the result of the callback to slots[0].
    public static Void __Write(Ptr slots, Type type, Object value)
    {
        if (type == typeof(Int8)) ((Ptr<Int8>)slots).Value = (Int8)value;
        else if (type == typeof(UInt8)) ((Ptr<UInt8>)slots).Value = (UInt8)value;
        else if (type == typeof(Int16)) ((Ptr<Int16>)slots).Value = (Int16)value;
        else if (type == typeof(UInt16)) ((Ptr<UInt16>)slots).Value = (UInt16)value;
        else if (type == typeof(Int32)) ((Ptr<Int32>)slots).Value = (Int32)value;
        else if (type == typeof(UInt32)) ((Ptr<UInt32>)slots).Value = (UInt32)value;
        else if (type == typeof(Int64)) ((Ptr<Int64>)slots).Value = (Int64)value;
        else if (type == typeof(UInt64)) ((Ptr<UInt64>)slots).Value = (UInt64)value;
        else if (type == typeof(Single)) ((Ptr<Single>)slots).Value = (Single)value;
        else if (type == typeof(Double)) ((Ptr<Double>)slots).Value = (Double)value;
        else if (type == typeof(Boolean)) ((Ptr<UInt8>)slots).Value = (Boolean)value? (UInt8)1 : (UInt8)0;
        else if (type == typeof(Char)) ((Ptr<UInt16>)slots).Value = (UInt16)(Char)value;
        else ((Ptr<Int64>)slots).Value = ((Ptr)value).ToInt64();
    }

    public static Ptr __Register(Action<Ptr> adapter, String signature)
    {
        Dictionary<Int32, Action<Ptr>> adapters = __Adapters();
        Int32 id = __next++;

        Ptr code = Internal.Callback_Create(id, signature);
        if (code.IsNull)
            throw new InvalidOperationException("the callback cannot be made (signature " + signature + ")");

        adapters[id] = adapter;
        __ids![code.ToInt64()] = id;

        return code;
    }

    // Gives the thunk back (the pointer must not be called after this).
    public static Void Free(Ptr code)
    {
        Dictionary<Int32, Action<Ptr>> adapters = __Adapters();
        Int32 id = 0;
        if (__ids!.TryGetValue(code.ToInt64(), out id))
        {
            __ids.Remove(code.ToInt64());
            adapters.Remove(id);
            Internal.Callback_Free(code);
        }
    }

}
