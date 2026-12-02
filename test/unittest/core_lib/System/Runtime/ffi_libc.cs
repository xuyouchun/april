// DllImport: the functions of the library of C of the system (the numbers, the strings as UTF-8 and UTF-16, a null string, the pointers and the arrays, a result that is a
// string, the errors of a library or of a function that is not there).

/* EXPECT

numbers 1.5 5000000000 7 6.5
memory 7 7 | 1 -1 -1 0 | 117901063 117901063
strings 6 5 True
results héllo True
chars 65 -1 1 0
rand True
errors DllNotFound EntryPointNotFound

*/

import System;

using System;
using System.Runtime.InteropServices;

class C
{
    const String Lib = "ucrtbase|libc.so.6|libSystem.dylib";

    [DllImport(Lib)] public static extern Single sqrtf(Single x);
    [DllImport(Lib)] public static extern Int64 llabs(Int64 x);
    [DllImport(Lib)] public static extern Single fmaf(Single a, Single b, Single c);
    [DllImport(Lib)] public static extern Double fma(Double a, Double b, Double c);
    [DllImport(Lib)] public static extern Ptr malloc(UInt64 size);
    [DllImport(Lib)] public static extern void free(Ptr p);
    [DllImport(Lib)] public static extern Ptr memset(Ptr p, Int32 value, UInt64 size);
    [DllImport(Lib)] public static extern Ptr memcpy(Ptr dst, Ptr src, UInt64 size);
    [DllImport(Lib)] public static extern Int64 strlen(String s);
    [DllImport("ucrtbase|libc.so.6|libSystem.dylib", CharSet = CharSet.Utf16)] public static extern Int64 wcslen(String s);
    [DllImport(Lib)] public static extern String strchr(Ptr s, Int32 c);
    [DllImport(Lib)] public static extern String getenv(String name);
    [DllImport(Lib)] public static extern Int32 toupper(Int32 c);
    [DllImport(Lib)] public static extern Int32 strcmp(String a, String b);
    [DllImport(Lib)] public static extern void srand(UInt32 seed);
    [DllImport(Lib)] public static extern Int32 rand();
    [DllImport(Lib, EntryPoint = "sqrt")] public static extern Double SquareRoot(Double x);

    [DllImport("no_such_library_for_april_tests")] public static extern Int32 Missing(Int32 x);
    [DllImport(Lib)] public static extern Int32 no_such_function_for_april_tests(Int32 x);
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("numbers " + C.sqrtf(2.25f) + " " + C.llabs(-5000000000L) + " " + C.fmaf(2.0f, 3.0f, 1.0f) + " " + C.fma(2.0, 3.0, 0.5));

        Ptr p = C.malloc(16);
        C.memset(p, 7, 16);
        Ptr<UInt8> bytes = p.As<UInt8>();
        String memory = "memory " + bytes[0] + " " + bytes[15];

        Int32[] a = new Int32[4];
        a[0] = 1;
        Ptr<Int32> pa = Ptr.AddressOf(a);
        C.memset((pa + 1).ToPtr(), 0xFF, 8);
        memory += " | " + a[0] + " " + a[1] + " " + a[2] + " " + a[3];

        Int32[] b = new Int32[4];
        C.memcpy(Ptr.AddressOf(b).ToPtr(), p, 16);
        Console.WriteLine(memory + " | " + b[0] + " " + b[3]);
        C.free(p);

        Console.WriteLine("strings " + C.strlen("héllo") + " " + C.wcslen("héllo") + " " + (C.getenv("APRIL_FFI_NO_SUCH_VARIABLE") == null));

        // The text that a function gives (the characters of UTF-8 of the memory of C) is a string.
        Ptr text = Marshal.StringToHGlobalUTF8("xhéllo");
        Console.WriteLine("results " + C.strchr(text, 104) + " " + (C.strchr(text, 122) == null));
        Marshal.FreeHGlobal(text);

        Console.WriteLine("chars " + C.toupper(97) + " " + C.strcmp("a", "b") + " " + C.strcmp("b", "a") + " " + C.strcmp("x", "x"));

        C.srand(1);
        Int32 r1 = C.rand();
        C.srand(1);
        Console.WriteLine("rand " + (r1 == C.rand()));

        String errors = "";
        try { C.Missing(1); } catch (DllNotFoundException e) { errors += "DllNotFound"; }
        try { C.no_such_function_for_april_tests(1); } catch (EntryPointNotFoundException e) { errors += " EntryPointNotFound"; }
        Console.WriteLine("errors " + errors);
    }
}
