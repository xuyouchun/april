// UInt<Size> and Int<Size>: the overflow, the other widths, the bits, the conversions, the text, a generic function.

/* EXPECT

0 True 4095 True 0 True 4032 False
255 4095 -5 -4
3 192 8 99 3 8
18446744073709551615 -9223372036854775808 18446744073709551615 True
1000 100000000000000000000 -5
caught
True False 12 -8388608
FFF 4095 111
7 46

*/

import System;

using System;
using System.Numerics;

class Program
{
    static T Add3<T>(T a, T b, T c) where T : IAdditionOperators<T, T, T>
    {
        return a + b + c;
    }

    [EntryPoint]
    public static void Main()
    {
        Boolean o1, o2, o3, o4;
        UInt<12> max = (UInt<12>)4095;
        UInt<12> s1 = UInt<12>.AddWithOverflow(max, (UInt<12>)1, out o1);
        UInt<12> s2 = UInt<12>.SubtractWithOverflow((UInt<12>)0, (UInt<12>)1, out o2);
        UInt<12> s3 = UInt<12>.MultiplyWithOverflow((UInt<12>)64, (UInt<12>)64, out o3);
        UInt<12> s4 = UInt<12>.MultiplyWithOverflow((UInt<12>)64, (UInt<12>)63, out o4);
        Console.WriteLine(s1.ToString() + " " + o1 + " " + s2.ToString() + " " + o2 + " " + s3.ToString() + " " + o3 + " " + s4.ToString() + " " + o4);

        Int<12> minus5 = (Int<12>)(-5);
        Console.WriteLine(max.Resize<8>().ToString() + " " + max.Resize<100>().ToString() + " " + minus5.Resize<20>().ToString() + " "
                + ((Int<12>)(-100)).Resize<4>().ToString());

        UInt<8> r = (UInt<8>)129;
        UInt<100> big = (UInt<100>)255;
        Console.WriteLine(UInt<8>.RotateLeft(r, 1).ToString() + " " + UInt<8>.RotateRight(r, 1).ToString() + " " + big.PopCount() + " "
                + ((UInt<100>)1).LeadingZeroCount() + " " + ((UInt<100>)8).TrailingZeroCount() + " " + big.GetBitLength());

        Console.WriteLine(UInt<64>.MaxValue.ToString() + " " + Int<64>.MinValue.ToString() + " " + Int<65>.MaxValue.ToString() + " "
                + (Int<65>.MaxValue + Int<65>.One == Int<65>.MinValue));

        Console.WriteLine(((Double)(UInt<100>)1000).ToString() + " " + ((UInt<100>)100000000000000000000.0).ToString() + " "
                + ((Int<24>)(-5.5)).ToString());

        try
        {
            UInt<100> zero = UInt<100>.Zero;
            UInt<100> x = big / zero;
            Console.WriteLine("not caught " + x.ToString());
        }
        catch (DivideByZeroException)
        {
            Console.WriteLine("caught");
        }

        Int<24> parsed;
        Console.WriteLine((Int<24>.Parse("-8388608") == Int<24>.MinValue) + " " + Int<24>.TryParse("8388608", out parsed) + " "
                + Int<24>.Parse(" +12 ").ToString() + " " + Int<24>.MinValue.ToString());

        Console.WriteLine(((Int<12>)(-1)).ToString("X") + " " + UInt<12>.Parse("0xFFF", 16).ToString() + " " + ((UInt<12>)7).ToString("B"));

        Console.WriteLine(Add3<UInt<24>>((UInt<24>)1, (UInt<24>)2, (UInt<24>)4).ToString() + " " + Add3<Int<100>>((Int<100>)20, (Int<100>)30, (Int<100>)(-4)).ToString());
    }
}
