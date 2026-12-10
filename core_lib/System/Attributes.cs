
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

[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage]
public class AttributeUsageAttribute : Attribute
{
    // Empty.
}

////////// ////////// ////////// ////////// //////////

// Core Compile Attribute
[AttributeUsage]
class __955825bf_d13a_4d1c_90d5_478e62ceaab6__ : Attribute
{
    // Empty.
};

[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage]
class InternalAttribute : Attribute
{
    // A function of the runtime (an extern method of System.Internal): true when it may be called by the threads at the same time, without
    // the lock of the runtime. It uses its arguments, the memory that they point to and its own data only: no table of the runtime, no
    // state that is shared (the console, the files, the handles). The strings that it makes are allocated by the allocator of the
    // strings, that takes the lock by itself. A function that is not marked is called with the lock.
    public Boolean ParallelSafe;
}

////////// ////////// ////////// ////////// //////////

[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage]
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

[__955825bf_d13a_4d1c_90d5_478e62ceaab6__, AttributeUsage]
public class EntryPointAttribute : Attribute
{
    // Empty.
};

////////// ////////// ////////// ////////// //////////

// The out param can be null when the method returns the value (see the nullable references):
// [MaybeNullWhen(false)] out T value.
[AttributeUsage]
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
[AttributeUsage]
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
[AttributeUsage]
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
