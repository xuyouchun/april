/*
 *  System.dll
 *
 *  IDynamicMembers: an object that has its own members (the members of a `dynamic` value).
 */

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// An object that has its own members: the member that is read, written or called is asked from it before the reflection looks at its type (ExpandoObject, a
// document of data).
public interface IDynamicMembers
{
    // Reads a member: false when the object has no member of the name.
    Boolean TryGetMember(String name, out Object? result);

    // Writes a member: false when the object has no member of the name (and cannot have it).
    Boolean TrySetMember(String name, Object? value);

    // Calls a member: false when the object has no method of the name.
    Boolean TryInvokeMember(String name, Array<Object?> args, out Object? result);
}
