/*
 *  System.dll
 *
 *  IDynamicInvoke: an object that is called as a function (d(1, 2) of a `dynamic` value).
 */

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// An object that is called as a function (d(1, 2) of a dynamic value; a member of an ExpandoObject that holds one is called by d.Name(1, 2)).
public interface IDynamicInvoke
{
    // Calls the object: false when it cannot be called with the arguments.
    Boolean TryInvoke(Array<Object?> args, out Object? result);
}
