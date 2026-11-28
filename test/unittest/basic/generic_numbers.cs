// The generic code that is run for a number (T is an Int32, a Double, a Char ...): the values of the params are loaded as numbers, the
// operators of the number are inlined, the jumps, the loops, the try blocks and the switch around them stay right.

/* EXPECT

Int8 3 10 10 True 16
UInt8 3 10 10 True 16
Int16 3 10 10 True 16
UInt16 3 10 10 True 16
Int32 3 10 10 True 16
UInt32 3 10 10 True 16
Int64 3 10 10 True 16
UInt64 3 10 10 True 16
Single 3.5 10.5 10.5 True 17.5
Double 3.5 10.5 10.5 True 17.5
Char a z z True
try 5 -1 7
switch 10 20 30 30

*/

import System;

using System;
using System.Numerics;

class Program
{
    static T Larger<T>(T a, T b) where T : IComparisonOperators<T, T, Boolean>
    {
        return a > b? a : b;
    }

    static T Smaller<T>(T a, T b) where T : IComparisonOperators<T, T, Boolean>
    {
        if (a < b)
            return a;

        return b;
    }

    // A loop, a branch and a local of the number.
    static T Walk<T>(T[] items, T start) where T : IComparisonOperators<T, T, Boolean>
    {
        T best = start;
        for (Int32 k = 0; k < items.Length; k++)
        {
            T item = items[k];
            if (item > best)
                best = item;
        }

        return best;
    }

    static Boolean Between<T>(T value, T low, T high) where T : IComparisonOperators<T, T, Boolean>
    {
        return value >= low && value <= high;
    }

    static T Sum<T>(T[] items) where T : INumberBase<T>
    {
        T total = T.Zero;
        for (Int32 k = 0; k < items.Length; k++)
            total = total + items[k];

        return total;
    }

    static T Safe<T>(T a, T b, T fallback) where T : INumberBase<T>
    {
        try
        {
            return a / b;
        }
        catch (DivideByZeroException)
        {
            return fallback;
        }
    }

    static T Pick<T>(Int32 which, T a, T b, T c) where T : IComparisonOperators<T, T, Boolean>
    {
        switch (which)
        {
            case 1: return a;
            case 2: return b;
            case 3: return c;
        }

        return Larger(a, Larger(b, c));
    }

    static String Row<T>(String name, T small, T big, T middle, T[] items) where T : IComparisonOperators<T, T, Boolean>
    {
        // (A call that gives a T is not a part of a text: the values are in variables.)
        T lowest = Smaller(small, big);
        T highest = Larger(small, big);
        T walked = Walk(items, small);

        return name + " " + lowest + " " + highest + " " + walked + " " + Between(middle, small, big);
    }

    static String NumRow<T>(String name, T small, T big, T middle, T[] items) where T : INumber<T>
    {
        T total = Sum(items);
        return Row(name, small, big, middle, items) + " " + total;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(NumRow<Int8>("Int8", (Int8)3, (Int8)10, (Int8)5, new Int8[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<UInt8>("UInt8", (UInt8)3, (UInt8)10, (UInt8)5, new UInt8[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<Int16>("Int16", (Int16)3, (Int16)10, (Int16)5, new Int16[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<UInt16>("UInt16", (UInt16)3, (UInt16)10, (UInt16)5, new UInt16[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<Int32>("Int32", (Int32)3, (Int32)10, (Int32)5, new Int32[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<UInt32>("UInt32", (UInt32)3, (UInt32)10, (UInt32)5, new UInt32[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<Int64>("Int64", (Int64)3, (Int64)10, (Int64)5, new Int64[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<UInt64>("UInt64", (UInt64)3, (UInt64)10, (UInt64)5, new UInt64[] { 1, 10, 5 }));
        Console.WriteLine(NumRow<Single>("Single", 3.5f, 10.5f, 5.5f, new Single[] { 1.5f, 10.5f, 5.5f }));
        Console.WriteLine(NumRow<Double>("Double", 3.5, 10.5, 5.5, new Double[] { 1.5, 10.5, 5.5 }));
        Console.WriteLine(Row<Char>("Char", 'a', 'z', 'm', new Char[] { 'b', 'z', 'm' }));

        Console.WriteLine("try " + Safe<Int32>(10, 2, -1) + " " + Safe<Int32>(10, 0, -1) + " " + Safe<Int64>(21, 3, -1));
        Console.WriteLine("switch " + Pick<Int32>(1, 10, 20, 30) + " " + Pick<Int32>(2, 10, 20, 30) + " " + Pick<Int32>(3, 10, 20, 30) + " "
                          + Pick<Int32>(9, 10, 20, 30));
    }
}
