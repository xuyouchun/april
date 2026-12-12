// The constant expressions that the compiler folds: the shifts (<< >> >>>) of every integer type (the count is masked with 31 or 63), the
// comparisons of characters and of strings, & | ^ of booleans, a string joined to a char, a boolean or a floating number (as ToString writes it),
// the limits of the numbers (Int32.MaxValue is a constant). They are const fields, case labels, default values, lengths of inline arrays, values of enums.
// A division by zero is not a constant: it raises the exception when it runs.

/* EXPECT

shift 8 -4 15 1099511627776 2147483648 16 2 9223372036854775808 -1 -2147483648 16 15
char True True False True
bool False True True False
string True False True ab a1 ac aTrue a1.5 a0.1 a1E-05 a1E+15
limits 2147483647 -2147483648 255 9223372036854775807 3.4028235E+38 1E-45
use 8 16 7 35 20
enum 7 1048576 1099511627776
case 10 20 80 99 98 0
zero True True

*/

import System;

using System;
using language csharp;

[Flags]
enum Perm { Read = 1 << 0, Write = 1 << 1, Exec = 1 << 2, All = Read | Write | Exec, Big = 1 << 20 }

enum Sized : Int64 { Huge = 1L << 40 }

struct Hold
{
    public Int32 Buf[(1 << 3) * 2];
    public UInt8 Tag[Int32.MaxValue >> 28];
}

class Program
{
    const Int32 Bits = 3;
    const Int32 Len = 1 << Bits;

    const Int32 S1 = 1 << 3, S2 = -16 >> 2, S3 = -1 >>> 28, S6 = (UInt8)1 << 4, S7 = 1 << 33, S9 = -1 >> 40, S10 = 1 << -1, S11 = 8 >> 1 << 2;
    const Int64 S4 = 1L << 40;
    const UInt32 S5 = 1u << 31;
    const UInt64 S8 = 1UL << 63, S12 = 0xFFFFFFFFFFFFFFFFUL >>> 60;

    const Boolean C1 = 'a' < 'b', C2 = 'a' != 'b', C3 = 'b' <= 'a', C4 = 'b' >= 'a';
    const Boolean B1 = true & false, B2 = true | false, B3 = true ^ false, B4 = true ^ true;
    const Boolean T1 = "a" == "a", T2 = "a" != "a", T3 = "a" + "b" == "ab";
    const String J1 = "a" + "b", J2 = "a" + 1, J3 = "a" + 'c', J4 = "a" + true, J5 = "a" + 1.5, J6 = "a" + 0.1, J7 = "a" + 1e-5, J8 = "a" + 1e15;

    const Int32 L1 = Int32.MaxValue, L2 = Int32.MinValue;
    const UInt8 L3 = UInt8.MaxValue;
    const Int64 L4 = Int64.MaxValue;
    const Single L5 = Single.MaxValue, L6 = Single.Epsilon;

    static Int32 Pick(Int32 v)
    {
        switch (v)
        {
            case 1 << 0: return 10;
            case 1 << 1: return 20;
            case Len: return 80;
            case Int32.MaxValue: return 99;
            case 'a' + 1: return 98;
            default: return 0;
        }
    }

    static Int32 Def(Int32 a = 1 << 4, String s = "a" + 1.5) { return a + s.Length; }

    static Int32 Zero() { return 0; }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("shift " + S1 + " " + S2 + " " + S3 + " " + S4 + " " + S5 + " " + S6 + " " + S7 + " " + S8 + " " + S9 + " " + S10 + " " + S11 + " " + S12);
        Console.WriteLine("char " + C1 + " " + C2 + " " + C3 + " " + C4);
        Console.WriteLine("bool " + B1 + " " + B2 + " " + B3 + " " + B4);
        Console.WriteLine("string " + T1 + " " + T2 + " " + T3 + " " + J1 + " " + J2 + " " + J3 + " " + J4 + " " + J5 + " " + J6 + " " + J7 + " " + J8);
        Console.WriteLine("limits " + L1 + " " + L2 + " " + L3 + " " + L4 + " " + L5 + " " + L6);

        Int32[] arr = new Int32[Len];
        Hold h = new Hold();
        const Int32 local = (1 << 5) | 3;
        Console.WriteLine("use " + arr.Length + " " + h.Buf.Length + " " + h.Tag.Length + " " + local + " " + Def());
        Console.WriteLine("enum " + (Int32)Perm.All + " " + (Int32)Perm.Big + " " + (Int64)Sized.Huge);
        Console.WriteLine("case " + Pick(1) + " " + Pick(2) + " " + Pick(8) + " " + Pick(Int32.MaxValue) + " " + Pick(98) + " " + Pick(5));

        Boolean a = false, b = false;
        try { Int32 x = 10 / 0; } catch (DivideByZeroException) { a = true; }
        try { Int32 y = 10 % Zero(); } catch (DivideByZeroException) { b = true; }
        Console.WriteLine("zero " + a + " " + b);
    }
}
