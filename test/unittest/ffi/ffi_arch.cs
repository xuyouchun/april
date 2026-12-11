// DllImport with the integers of the width of the pointer (NInt, NUInt): intptr_t and uintptr_t of C, as the value, as the result and by out.

/* EXPECT

add 5 -3 True
shift 40 1
out -8 24
size 8 8

*/

import System;

using System;
using System.Runtime.InteropServices;

class H
{
    const String Lib = "ffi_helper";

    [DllImport(Lib)] public static extern NInt ffi_nint_add(NInt a, NInt b);
    [DllImport(Lib)] public static extern NUInt ffi_nuint_shift(NUInt a, Int32 n);
    [DllImport(Lib)] public static extern void ffi_nint_out(out NInt result, out NUInt unsigned_result);
    [DllImport(Lib)] public static extern NInt ffi_nint_size();
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        NInt a = 2, b = 3;
        Console.WriteLine("add " + H.ffi_nint_add(a, b) + " " + H.ffi_nint_add(-5, 2) + " " + (H.ffi_nint_add(NInt.MaxValue, 1) == NInt.MinValue));

        NUInt u = 5;
        Console.WriteLine("shift " + H.ffi_nuint_shift(u, 3) + " " + H.ffi_nuint_shift(1, 0));

        NInt r; NUInt q;
        H.ffi_nint_out(out r, out q);
        Console.WriteLine("out " + r + " " + q);

        Console.WriteLine("size " + H.ffi_nint_size() + " " + NInt.Size);
    }
}
