
/*
 *  System.dll
 *
 */

////////// ////////// ////////// ////////// //////////

[Internal]
public class Attribute
{
    // Empty.
}

////////// ////////// ////////// ////////// //////////

// What an attribute can be put on (AttributeUsage(validOn)).
[Flags]
public enum AttributeTargets
{
    Assembly         = 1,
    Module           = 2,
    Class            = 4,
    Struct           = 8,
    Enum             = 16,
    Constructor      = 32,
    Method           = 64,
    Property         = 128,
    Field            = 256,
    Event            = 512,
    Interface        = 1024,
    Parameter        = 2048,
    Delegate         = 4096,
    ReturnValue      = 8192,
    GenericParameter = 16384,
    All              = 32767,
}

// What an attribute class can be put on, whether it can be put more than once on the same thing, and whether the types that derive from the type
// that has it have it too (the reflection with inherit). The compiler checks the first two where the attribute is written:
// [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true, Inherited = false)].
[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage(AttributeTargets.Class)]
public class AttributeUsageAttribute : Attribute
{
    // Constructor.
    public AttributeUsageAttribute(AttributeTargets validOn)
    {
        ValidOn = validOn;
    }

    // What the attribute can be put on.
    public AttributeTargets ValidOn { get; private set; }

    // Whether it can be put more than once on the same thing (false by default).
    public Boolean AllowMultiple { get; set; }

    // Whether the types that derive from the type that has it, and the methods that override the method that has it, have it too (true by default).
    public Boolean Inherited { get; set; } = true;
}

////////// ////////// ////////// ////////// //////////

// Core Compile Attribute
[AttributeUsage(AttributeTargets.Class)]
class __955825bf_d13a_4d1c_90d5_478e62ceaab6__ : Attribute
{
    // Empty.
};

[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface | AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Property | AttributeTargets.Field)]
class InternalAttribute : Attribute
{
    // A function of the runtime (an extern method of System.Internal): true when it may be called by the threads at the same time, without
    // the lock of the runtime. It uses its arguments, the memory that they point to and its own data only: no table of the runtime, no
    // state that is shared (the console, the files, the handles). The strings that it makes are allocated by the allocator of the
    // strings, that takes the lock by itself. A function that is not marked is called with the lock.
    public Boolean ParallelSafe;
}

////////// ////////// ////////// ////////// //////////

[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor)]
public class InlineAttribute : Attribute
{
    // Constructor.
    public InlineAttribute()
    {

    }

    // Constructor.
    public InlineAttribute(Boolean value)
    {

    }
}

////////// ////////// ////////// ////////// //////////

[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage(AttributeTargets.Method)]
public class EntryPointAttribute : Attribute
{
    // Empty.
};

////////// ////////// ////////// ////////// //////////

// The out param can be null when the method returns the value (see the nullable references):
// [MaybeNullWhen(false)] out T value.
[AttributeUsage(AttributeTargets.Parameter)]
public class MaybeNullWhenAttribute : Attribute
{
    // Constructor.
    public MaybeNullWhenAttribute(Boolean returnValue)
    {

    }
}

////////// ////////// ////////// ////////// //////////

// An enum whose values are bit flags: the text of a value that is the or of items is the names, separated by commas
// (Read, Write).
[AttributeUsage(AttributeTargets.Enum)]
public class FlagsAttribute : Attribute
{
    // Empty.
}

////////// ////////// ////////// ////////// //////////

// The default value of a param of a delegate type that is written with the names and the defaults of its params
// (Delegate<Int32, Int32 a, Int32 b = 2>). The compiler writes it on the field, the property, the method (its return type), the param and the
// typedef that have such a type, so that another assembly can use the defaults. Path tells the type: it is empty for the type of the member,
// "1.0" for the first generic argument of its second generic argument (List<Delegate<Int32, Int32 a = 2>> is "0"); Slot is the index of the
// type argument of the delegate (the first one is the return type), Value is the constant.
[AttributeUsage(AttributeTargets.All, AllowMultiple = true)]
public class DelegateDefaultAttribute : Attribute
{
    // Constructor.
    public DelegateDefaultAttribute(String path, Int32 slot, Object value)
    {
        Path = path;
        Slot = slot;
        Value = value;
    }

    // The place of the delegate type in the type of the member.
    public String Path { get; set; }

    // The index of the type argument.
    public Int32 Slot { get; set; }

    // The default value.
    public Object Value { get; set; }
}

////////// ////////// ////////// ////////// //////////

// Marks a type or a member that should not be used any more: the compiler warns (AP4013) where it is used, with the message; with error = true
// it is an error (AP3242). [Obsolete], [Obsolete("use Run2")], [Obsolete("use Run2", true)].
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Constructor | AttributeTargets.Method
                | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event | AttributeTargets.Interface | AttributeTargets.Delegate,
                Inherited = false)]
public class ObsoleteAttribute : Attribute
{
    // Constructors.
    public ObsoleteAttribute()
    {
        Message = "";
    }

    public ObsoleteAttribute(String message)
    {
        Message = message;
    }

    public ObsoleteAttribute(String message, Boolean error)
    {
        Message = message;
        IsError = error;
    }

    // What to use instead, or why.
    public String Message { get; private set; }

    // Whether using it is an error.
    public Boolean IsError { get; private set; }
}
