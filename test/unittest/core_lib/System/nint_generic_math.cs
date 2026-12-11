// NInt and NUInt through the interfaces of the numbers (IBinaryInteger<T>, IMinMaxValue<T>): the same code works for the integers of the width of
// the machine, whatever their width is.

/* EXPECT

NInt 17 12 4 True 4 4 True
NUInt 17 12 4 True 4 4 True
create 200 200 -1 True True
saturate True True
bits 3 True True True
divrem 3 2
sort 1 2 3 4 5
sum 15

*/

import System;

using System;
using System.Numerics;
using System.Collections;
using language csharp;

class Program
{
    static String Show<T>(String name, T a, T b) where T : IBinaryInteger<T>, IMinMaxValue<T>
    {
        T r = a * b + T.One;
        T two = T.One + T.One;
        T shifted = (a << 1) >> 1;
        return name + " " + r + " " + (a + b * two) + " " + (a % (b + T.One)) + " " + (T.MaxValue > T.MinValue) + " " + T.Abs(a) + " " + T.Max(a, b) + " " + (shifted == a);
    }

    static T Checked<T, TOther>(TOther value) where T : IBinaryInteger<T> where TOther : IBinaryInteger<TOther> => T.CreateChecked(value);

    static T Truncating<T, TOther>(TOther value) where T : IBinaryInteger<T> where TOther : IBinaryInteger<TOther> => T.CreateTruncating(value);

    static T Saturating<T, TOther>(TOther value) where T : IBinaryInteger<T> where TOther : IBinaryInteger<TOther> => T.CreateSaturating(value);

    static T Total<T>(List<T> items) where T : IBinaryInteger<T>
    {
        T sum = T.Zero;
        foreach (T x in items)
            sum += x;

        return sum;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Show<NInt>("NInt", 4, 4));
        Console.WriteLine(Show<NUInt>("NUInt", 4, 4));

        Console.WriteLine("create " + Checked<NUInt, Int32>(200) + " " + Truncating<NInt, UInt32>(200) + " " + Truncating<NInt, Int64>(-1)
                          + " " + (Truncating<NUInt, Int64>(-1) == NUInt.MaxValue) + " " + (Saturating<NInt, Int64>(5) == 5));
        Console.WriteLine("saturate " + (Saturating<NUInt, Int32>(-5) == 0) + " " + (Saturating<NInt, UInt64>((UInt64)18446744073709551615) == NInt.MaxValue));

        Console.WriteLine("bits " + NInt.PopCount(7) + " " + NUInt.IsPow2(64) + " " + (NInt.Log2(1024) == 10) + " " + (NUInt.RotateLeft(1, 1) == 2));

        Tuple<NInt, NInt> dr = NInt.DivRem(17, 5);
        Console.WriteLine("divrem " + dr.Item1 + " " + dr.Item2);

        List<NInt> list = new List<NInt>();
        list.Add(5); list.Add(2); list.Add(4); list.Add(1); list.Add(3);
        list.Sort();
        Console.WriteLine("sort " + list[0] + " " + list[1] + " " + list[2] + " " + list[3] + " " + list[4]);
        Console.WriteLine("sum " + Total<NInt>(list));
    }
}
