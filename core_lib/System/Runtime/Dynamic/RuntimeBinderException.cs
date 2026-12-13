/*
 *  System.dll
 *
 *  RuntimeBinderException: the exception of a binding of `dynamic` that fails.
 */

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The exception of a binding that fails: the member that the object has not, the operator that its type has not, the conversion that is not made.
public class RuntimeBinderException : SystemException
{
    public RuntimeBinderException() { }

    public RuntimeBinderException(String? message) : base(message) { }
}
