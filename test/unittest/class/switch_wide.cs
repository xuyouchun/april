// A switch on a value of 64 bits (Int64, UInt64) or of the width of a pointer (NInt, NUInt): all the bits of the value are compared, the labels can be
// wider than Int32, and goto case, default and a case that is a group of labels work as they do for Int32.

/* EXPECT

a 1 2 3 0
b 10 20 0 30
c 2 2 9
d 1 1 3
e 7 8 9
f 1 2 5
g 4 3 2 1

*/

import System;

using System;
using language csharp;

class Program
{
    const Int64 Big = 5000000000;

    static Int32 A(Int64 v)
    {
        switch (v)
        {
            case 5: return 1;
            case Big: return 2;
            case -7: return 3;
            default: return 0;
        }
    }

    // The low 32 bits of the value are those of a label: it is not a case.
    static Int32 B(UInt64 v)
    {
        switch (v)
        {
            case 5: return 10;
            case 0xFFFFFFFFFFUL: return 20;
            case 0x8000000000000000UL: return 30;
            default: return 0;
        }
    }

    static Int32 C(NInt v)
    {
        Int32 r = 9;
        switch (v)
        {
            case 1:
                r = 1;
                goto case 2;
            case 2:
                r = r == 1? 2 : 2;
                break;
            default:
                break;
        }
        return r;
    }

    static Int32 D(NUInt v)
    {
        switch (v)
        {
            case 1:
            case 2:
                return 1;
            case 3:
                goto default;
            default:
                return v == 3? 3 : 2;
        }
    }

    static Int32 E(Int64 v)
    {
        switch (v & 0xFF)
        {
            case 1: return 7;
            case 2: return 8;
            default: return 9;
        }
    }

    static Int32 F(Int64 v)
    {
        switch (v)
        {
            case 1 when v > 0: return 1;
            case 2: return 2;
            default: return 5;
        }
    }

    static Int32 G(Int64 v)
    {
        Int32 n = 0;
        switch (v)
        {
            case 1:
                n += 1;
                goto case 2;
            case 2:
                n += 1;
                goto case 3;
            case 3:
                n += 1;
                goto case 4;
            case 4:
                n += 1;
                break;
        }
        return n;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("a " + A(5) + " " + A(Big) + " " + A(-7) + " " + A(5 + 0x100000000));
        Console.WriteLine("b " + B(5) + " " + B(0xFFFFFFFFFFUL) + " " + B(0x100000005UL) + " " + B(0x8000000000000000UL));
        Console.WriteLine("c " + C(1) + " " + C(2) + " " + C(3));
        Console.WriteLine("d " + D(1) + " " + D(2) + " " + D(3));
        Console.WriteLine("e " + E(1) + " " + E(0x102) + " " + E(0x100));
        Console.WriteLine("f " + F(1) + " " + F(2) + " " + F(0x100000001));
        Console.WriteLine("g " + G(1) + " " + G(2) + " " + G(3) + " " + G(4));
    }
}
