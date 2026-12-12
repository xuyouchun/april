/*
 *  System.dll
 *
 */

////////// ////////// ////////// ////////// //////////

namespace Runtime.CompilerServices;

// A param that has it takes, when the call does not give its argument, the name of the member (method, property, ...) that makes
// the call. The param is a String with a default value: void Log(String text, [CallerMemberName] String member = "").
[AttributeUsage(AttributeTargets.Parameter)]
public class CallerMemberNameAttribute : Attribute
{
    public CallerMemberNameAttribute()
    {

    }
}

// A param that has it takes, when the call does not give its argument, the path of the source file of the call.
[AttributeUsage(AttributeTargets.Parameter)]
public class CallerFilePathAttribute : Attribute
{
    public CallerFilePathAttribute()
    {

    }
}

// A param that has it takes, when the call does not give its argument, the line (the first is 1) of the call in the source file.
[AttributeUsage(AttributeTargets.Parameter)]
public class CallerLineNumberAttribute : Attribute
{
    public CallerLineNumberAttribute()
    {

    }
}
