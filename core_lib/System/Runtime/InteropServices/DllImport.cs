/*
 *  System.dll
 *
 *  DllImport: a method that is `static extern` and has this attribute is a function of a dynamic library of C (OpenBLAS, the library of C of the system).
 *  The call is made by the runtime (libffi in the interpreter), with the values of the arguments as the C function takes them:
 *
 *      [DllImport("libm", EntryPoint = "cbrt")]
 *      static extern Double Cbrt(Double x);
 *
 *  The types that are passed as they are: the numbers (Int8 ... Int64, UInt8 ... UInt64, Single, Double), Boolean (one byte), Char (16 bits), the enums (the
 *  number that they are), Ptr and Ptr<T> (the address). A String is the text that the function takes: UTF-8 with a 0 at the end (the default), or UTF-16
 *  (CharSet.Utf16); a null string is a null pointer. The text is copied to memory that lives while the call lasts. The result of a function that returns a
 *  String is the string that the characters of UTF-8 are (the function keeps its memory). The array of a function is its address (&a[0] of Ptr), that is
 *  valid while the method that has it runs. Structs, callbacks (delegates) and ref / out params are not supported yet.
 */

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

// The encoding of the strings that are passed to a function (and of the string that it returns).
public enum CharSet
{
    Utf8  = 0,      // 8 bit characters, the default (also Ansi).
    Utf16 = 1,      // 16 bit characters (the functions "W" of Windows).
}

////////// ////////// ////////// ////////// //////////

[AttributeUsage(AttributeTargets.Method)]
public class DllImportAttribute : Attribute
{
    // The name of the library: a path, or a name that is searched ("openblas", "libm.so.6"); the extension of the system is added when there is none.
    // Several names can be written, separated by | ("ucrtbase|libc.so.6|libSystem.dylib"): the first library that can be loaded is the one.
    public String Library;

    // The name of the function in the library, the name of the method when it is null.
    public String? EntryPoint;

    // The encoding of the strings.
    public CharSet CharSet;

    public DllImportAttribute(String library) { Library = library; }
}

////////// ////////// ////////// ////////// //////////

// A library of the dynamic libraries was not found (or could not be loaded).
public class DllNotFoundException : SystemException
{
    public DllNotFoundException() { }

    public DllNotFoundException(String? message) : base(message) { }
}

////////// ////////// ////////// ////////// //////////

// The function of a DllImport is not in the library.
public class EntryPointNotFoundException : SystemException
{
    public EntryPointNotFoundException() { }

    public EntryPointNotFoundException(String? message) : base(message) { }
}
