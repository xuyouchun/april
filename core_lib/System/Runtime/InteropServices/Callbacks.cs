/*
 *  System.dll
 *
 *  Callbacks: a delegate becomes a function pointer of C (Marshal.GetFunctionPointerForDelegate), for the functions of the libraries
 *  that take a callback ([DllImport] declarations take it as a void *). The thunk (libffi closure, rtlib) packs the arguments of C into 8 byte
 *  slots and the engine runs Dispatch(id, slots); slots[0] is the result. The engines find Dispatch by its name.
 *
 *  The parameters and the result are numbers, Boolean, Char and pointers (not strings, not structs by value). A callback must be called by the
 *  thread that is inside a call of C that the program made (a callback from another thread of C is not supported). The delegate is kept
 *  alive until FreeFunctionPointer.
 */

using Collections;
using Reflection;

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

internal static class Callbacks
{
    // The registered adapters: id to the function that reads the slots, calls the delegate, and writes the result.
    private static Dictionary<Int32, Action<void *>>? __adapters;
    private static Dictionary<Int64, Int32>? __ids;
    private static Int32 __next = 1;

    private static Dictionary<Int32, Action<void *>> __Adapters()
    {
        if (__adapters == null)
        {
            __adapters = new Dictionary<Int32, Action<void *>>();
            __ids = new Dictionary<Int64, Int32>();
        }

        return __adapters;
    }

    // Runs by the engine when C calls a thunk.
    public static Void Dispatch(Int32 id, void * slots)
    {
        Action<void *> adapter = default;
        if (__Adapters().TryGetValue(id, out adapter))
            adapter(slots);
    }

    // The letter of a type in the signature of a call (see docs/ffi.md).
    public static Char Letter(Type type)
    {
        if (type == typeof(SByte)) return 'b';
        if (type == typeof(Byte)) return 'B';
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
        if (type == typeof(void *)) return 'p';

        throw new ArgumentException("the type " + type.NameInAssembly + " cannot be a parameter of a callback");
    }

    // Reads the argument of a slot as an object of the type.
    public static Object Read(void * slots, Int32 index, Type type)
    {
        void * slot = slots + (Int64)(index * 8);

        if (type == typeof(SByte)) return *(SByte *)slot;
        if (type == typeof(Byte)) return *(Byte *)slot;
        if (type == typeof(Int16)) return *(Int16 *)slot;
        if (type == typeof(UInt16)) return *(UInt16 *)slot;
        if (type == typeof(Int32)) return *(Int32 *)slot;
        if (type == typeof(UInt32)) return *(UInt32 *)slot;
        if (type == typeof(Int64)) return *(Int64 *)slot;
        if (type == typeof(UInt64)) return *(UInt64 *)slot;
        if (type == typeof(Single)) return *(Single *)slot;
        if (type == typeof(Double)) return *(Double *)slot;
        if (type == typeof(Boolean)) return *(Byte *)slot != 0;
        if (type == typeof(Char)) return (Char)(*(UInt16 *)slot);

        return Ptr.FromInt64(*(Int64 *)slot);
    }

    // Writes the result of the callback to slots[0].
    public static Void Write(void * slots, Type type, Object value)
    {
        if (type == typeof(SByte)) *(SByte *)slots = (SByte)value;
        else if (type == typeof(Byte)) *(Byte *)slots = (Byte)value;
        else if (type == typeof(Int16)) *(Int16 *)slots = (Int16)value;
        else if (type == typeof(UInt16)) *(UInt16 *)slots = (UInt16)value;
        else if (type == typeof(Int32)) *(Int32 *)slots = (Int32)value;
        else if (type == typeof(UInt32)) *(UInt32 *)slots = (UInt32)value;
        else if (type == typeof(Int64)) *(Int64 *)slots = (Int64)value;
        else if (type == typeof(UInt64)) *(UInt64 *)slots = (UInt64)value;
        else if (type == typeof(Single)) *(Single *)slots = (Single)value;
        else if (type == typeof(Double)) *(Double *)slots = (Double)value;
        else if (type == typeof(Boolean)) *(Byte *)slots = (Boolean)value? (Byte)1 : (Byte)0;
        else if (type == typeof(Char)) *(UInt16 *)slots = (UInt16)(Char)value;
        else if (type != typeof(Void)) *(Int64 *)slots = ((void *)value).ToInt64();
    }

    // The function pointer of a delegate (`boxed` is the delegate, `type` its type): the Invoke of the delegate is called through the
    // reflection with the arguments that are read from the slots.
    public static void * Create(Type type, Object boxed)
    {
        Method method = type.GetMethods("Invoke")[0];
        Object target = boxed;
        Array<Parameter> parameters = method.GetParameters();
        Type returnType = method.ReturnType;

        String signature = "";
        for (Int32 i = 0; i < parameters.Length; i++)
            signature += Letter(parameters[i].ParameterType!);

        signature += ">" + (returnType == typeof(Void)? 'v' : Letter(returnType));

        Dictionary<Int32, Action<void *>> adapters = __Adapters();
        Int32 id = __next++;

        void * code = Internal.Callback_Create(id, signature);
        if (code.IsNull)
            throw new InvalidOperationException("the callback cannot be made (signature " + signature + ")");

        adapters[id] = slots => {
            Object?[] arguments = new Object?[parameters.Length];
            for (Int32 i = 0; i < parameters.Length; i++)
                arguments[i] = Read(slots, i + 1, parameters[i].ParameterType!);

            Object? result = method.Invoke(target, arguments);
            if (returnType != typeof(Void))
                Write(slots, returnType, result!);
        };
        __ids![code.ToInt64()] = id;

        return code;
    }

    // Gives the thunk back (the pointer must not be called after this).
    public static Void Free(void * code)
    {
        Dictionary<Int32, Action<void *>> adapters = __Adapters();
        Int32 id = 0;
        if (__ids!.TryGetValue(code.ToInt64(), out id))
        {
            __ids.Remove(code.ToInt64());
            adapters.Remove(id);
            Internal.Callback_Free(code);
        }
    }
}
