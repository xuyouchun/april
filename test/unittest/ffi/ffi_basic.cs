// DllImport with a library of C that is made for the test: ref and out params, arrays of strings (char **), the messages of the exceptions, and the
// named argument that follows an argument that is a name (CharSet = CharSet.Utf16 after a constant).

/* EXPECT

divmod 3 2
scale 7.5
flags 1 90 True
count 3 0 True
lengths 14 10
items alpha gamma
greeting hello world hello nobody
wide 8 233 19990
message True True

*/

import System;

using System;
using System.Runtime.InteropServices;

class H
{
    const String Lib = "ffi_helper";

    [DllImport(Lib)] public static extern void ffi_divmod(Int32 a, Int32 b, out Int32 quotient, out Int32 remainder);
    [DllImport(Lib)] public static extern void ffi_scale(ref Double value, Double factor);
    [DllImport(Lib)] public static extern void ffi_set_flag(out UInt8 flag, out Char letter, out Ptr pointer);
    [DllImport(Lib)] public static extern Int32 ffi_count(String[] items);
    [DllImport(Lib)] public static extern Int64 ffi_total_length(String[] items);
    [DllImport(Lib)] public static extern String ffi_item(String[] items, Int32 index);
    [DllImport(Lib, CharSet = CharSet.Utf16)] public static extern Int64 ffi_wide_total_length(String[] items);
    [DllImport(Lib)] public static extern String ffi_greeting(String name);
    [DllImport(Lib, CharSet = CharSet.Utf16)] public static extern String ffi_wide_greeting();

    [DllImport("no_such_library_for_april_tests")] public static extern Int32 Missing(Int32 x);
    [DllImport(Lib)] public static extern Int32 no_such_function_for_april_tests(Int32 x);
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 q, r;
        H.ffi_divmod(17, 5, out q, out r);
        Console.WriteLine("divmod " + q + " " + r);

        Double d = 2.5;
        H.ffi_scale(ref d, 3.0);
        Console.WriteLine("scale " + d);

        UInt8 flag; Char letter; Ptr pointer;
        H.ffi_set_flag(out flag, out letter, out pointer);
        Console.WriteLine("flags " + flag + " " + (Int32)letter + " " + !pointer.IsNull);

        String[] items = new String[] { "alpha", "beta", "gamma" };
        Console.WriteLine("count " + H.ffi_count(items) + " " + H.ffi_count(new String[0]) + " " + (H.ffi_count(null) == 0));
        Console.WriteLine("lengths " + H.ffi_total_length(items) + " " + H.ffi_wide_total_length(new String[] { "héllo", "wörld" }));
        Console.WriteLine("items " + H.ffi_item(items, 0) + " " + H.ffi_item(items, 2));
        Console.WriteLine("greeting " + H.ffi_greeting("world") + " " + H.ffi_greeting(null));
        String wide = H.ffi_wide_greeting();
        Console.WriteLine("wide " + wide.Length + " " + (Int32)wide[1] + " " + (Int32)wide[6]);

        String m1 = "", m2 = "";
        try { H.Missing(1); } catch (DllNotFoundException e) { m1 = e.Message; }
        try { H.no_such_function_for_april_tests(1); } catch (EntryPointNotFoundException e) { m2 = e.Message; }
        Console.WriteLine("message " + m1.Contains("no_such_library_for_april_tests") + " " + m2.Contains("no_such_function_for_april_tests"));
    }
}
