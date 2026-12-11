// NInt and NUInt: the integers of the width of the machine that runs the program (32 or 64 bits). The width is known when the program runs, so
// the results here do not depend on it. Arithmetic, wrapping, checked, shifts, conversions (the integers that fit 32 bits convert implicitly), arrays,
// fields, ref / out, generic collections, boxing, and the conversions with Ptr.

/* EXPECT

size True True
arith 5 8 39 7 28
cmp True False True
conv 39 39 2 1 -5
arr 60 4
struct -3 9 -6
out 41 6
list 123
overflow
wrap True
bits 8 True 3
shift 1 1048576 -2 15
parse -123 456 False
fmt True True
box 7 True False 8
convert -5 6 3 4
implicit 70000 5 3 8
ptr 4096 4104 4096
limits True True True
mixed 7 -1 4294967296

*/

import System;

using System;
using System.Collections;
using language csharp;

struct S
{
    public NInt A;
    public NUInt B;
}

class Program
{
    static NInt Twice(NInt x) { return x * 2; }
    static void Out(out NInt r, ref NUInt q) { r = 41; q += 1; }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("size " + (NInt.Size == 4 || NInt.Size == 8) + " " + (NInt.Size == NUInt.Size));

        Int64 v = 5;
        NInt a = (NInt)v;
        NInt b = a + 3;
        NInt c = b * a - 1;
        NUInt u = 7;
        NUInt w = u << 2;
        Console.WriteLine("arith " + a + " " + b + " " + c + " " + u + " " + w);
        Console.WriteLine("cmp " + (a < b) + " " + (u >= w) + " " + (c == 39));
        Int64 back = c;
        Console.WriteLine("conv " + back + " " + (Int32)c + " " + (a / 2) + " " + (a % 2) + " " + (-a));

        NInt[] arr = new NInt[4];
        for (Int32 i = 0; i < 4; i++) arr[i] = i * 10;
        NInt sum = 0;
        for (Int32 i = 0; i < 4; i++) sum += arr[i];
        Console.WriteLine("arr " + sum + " " + arr.Length);

        S s;
        s.A = -3; s.B = 9;
        Console.WriteLine("struct " + s.A + " " + s.B + " " + Twice(s.A));

        NInt r; NUInt q = 5;
        Out(out r, ref q);
        Console.WriteLine("out " + r + " " + q);

        List<NInt> list = new List<NInt>();
        list.Add(3); list.Add(1); list.Add(2);
        list.Sort();
        Console.WriteLine("list " + list[0] + list[1] + list[2]);

        NInt m = NInt.MaxValue;
        try { NInt z = checked(m + 1); Console.WriteLine("nocheck"); }
        catch (OverflowException) { Console.WriteLine("overflow"); }
        Console.WriteLine("wrap " + (m + 1 == NInt.MinValue));

        Console.WriteLine("bits " + NInt.PopCount(255) + " " + (NUInt.LeadingZeroCount(1) == (NUInt)(NUInt.Size * 8 - 1)) + " " + NInt.TrailingZeroCount(8));
        Console.WriteLine("shift " + (NUInt)1 + " " + ((NUInt)1 << 20) + " " + (NInt.MinValue >> (NInt.Size * 8 - 2)) + " " + (NUInt.MaxValue >>> (NUInt.Size * 8 - 4)));
        Console.WriteLine("parse " + NInt.Parse("-123") + " " + NUInt.Parse("456") + " " + NInt.TryParse("zz", out r));
        Console.WriteLine("fmt " + (((NUInt)255).ToString("X") == "FF") + " " + (((NInt)(-1)).ToString("X").Length == NInt.Size * 2));
        Object o = (NInt)7;
        Console.WriteLine("box " + o + " " + (o is NInt) + " " + (o is NUInt) + " " + ((NInt)o + 1));
        Console.WriteLine("convert " + (Int64)(NInt)(-5) + " " + (UInt64)(NUInt)6 + " " + (Single)(NInt)3 + " " + (Double)(NUInt)4);
        Int32 i32 = 70000;
        NInt n32 = i32;
        NUInt u32 = (UInt32)5;
        Console.WriteLine("implicit " + n32 + " " + u32 + " " + (NInt)3.7 + " " + (NUInt)(UInt64)8);
        Ptr p = Ptr.FromInt64(4096);
        NUInt pu = (NUInt)p;
        Ptr p2 = (Ptr)(pu + 8);
        Console.WriteLine("ptr " + pu + " " + p2.ToInt64() + " " + (NInt)p);
        Console.WriteLine("limits " + (NInt.MinValue < 0) + " " + (NInt.MaxValue > 0) + " " + (NUInt.MinValue == 0 && NUInt.MaxValue > 0));

        // NInt with the other integers.
        NInt mixed = (NInt)3 + (Int8)4;
        NInt neg = (NInt)(-1) + (Int16)0;
        Int64 wide = (Int64)(NInt)4294967295 + 1;
        Console.WriteLine("mixed " + mixed + " " + neg + " " + (NInt.Size == 8? wide : 4294967296));
    }
}
