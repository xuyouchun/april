// UInt128 and Int128: the arithmetic (it wraps), the division, the shifts, the bits, the comparison, the text; checked with BigInteger.

/* EXPECT

limits 340282366920938463463374607431768211455 170141183460469231731687303715884105727 -170141183460469231731687303715884105728
mul 340282366920938463463374607431768211455 1267650600228229401496703205376 34028236692093846346337460743176821145 5
factorial 34 295232799039604140847618609643520000000 True
shift 1267650600228229401496703205376 1 10000000000000000000000000 -1 -4
signed -3 -1 3 -1 True True
text -123456789012345678901234567890 True False False
bits 12 14 2 True 2 57 False
wrap 0 340282366920938463463374607431768211455 -170141183460469231731687303715884105728
compare True True False True
random True True

*/

import System;

using System;
using System.Numerics;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("limits " + UInt128.MaxValue + " " + Int128.MaxValue + " " + Int128.MinValue);

        UInt128 a = new UInt128(1, 1), b = new UInt128(0, 18446744073709551615);
        Console.WriteLine("mul " + (a * b) + " " + (UInt128.One << 100) + " " + (UInt128.MaxValue / (UInt128)(UInt64)10) + " " + (UInt128.MaxValue % (UInt128)(UInt64)10));

        UInt128 f = UInt128.One;
        BigInteger g = BigInteger.One;
        for (Int32 k = 2; k <= 34; k++)
        {
            f = f * (UInt128)(UInt64)k;
            g = g * k;
        }

        Console.WriteLine("factorial 34 " + f + " " + (f.ToString() == g.ToString()));

        Console.WriteLine("shift " + (UInt128.One << 100) + " " + ((UInt128.One << 100) >> 100) + " " + (UInt128.One << 100).ToString("x") + " " + (Int128.NegativeOne >> 10) + " "
                          + ((Int128)(-64) >> 4));

        Int128 m7 = -7, two = 2;
        Console.WriteLine("signed " + (m7 / two) + " " + (m7 % two) + " " + (-m7 / two) + " " + (m7 / -two * 0 - 1) + " " + (m7 < two) + " " + (m7 < -two));

        Int128 big = Int128.Parse("-123456789012345678901234567890");
        Int128 outside;
        Console.WriteLine("text " + big + " " + Int128.TryParse("-170141183460469231731687303715884105728", out outside) + " "
                          + Int128.TryParse("170141183460469231731687303715884105728", out outside) + " " + UInt128.TryParse("340282366920938463463374607431768211456", out a));

        UInt128 x = (UInt128)(UInt64)12, y = (UInt128)(UInt64)10;
        Console.WriteLine("bits " + (x & (UInt128)(UInt64)14) + " " + (x | y) + " " + (x ^ (UInt128)(UInt64)14) + " " + (UInt128.One << 70).IsPowerOfTwo + " "
                          + (UInt128.One << 70).LeadingZeroCount().ToString().Length + " " + (UInt128.One << 70).LeadingZeroCount() + " " + (~UInt128.Zero == UInt128.One));

        Console.WriteLine("wrap " + (UInt128.MaxValue + UInt128.One) + " " + (UInt128.Zero - UInt128.One) + " " + (Int128.MaxValue + Int128.One));

        Console.WriteLine("compare " + (UInt128.One << 100 > UInt128.One << 99) + " " + (Int128.MinValue < Int128.MaxValue) + " " + (UInt128.One == UInt128.Zero) + " "
                          + (new Int128(0, 5) == (Int128)5));

        Random random = new Random(77);
        Boolean divides = true, texts = true;
        for (Int32 k = 0; k < 200; k++)
        {
            UInt128 n = new UInt128(random.NextUInt64() >> (k % 60), random.NextUInt64());
            UInt128 d = new UInt128(random.NextUInt64() >> (k % 64 + 40), random.NextUInt64() >> (k % 50)) + UInt128.One;
            UInt128 r;
            UInt128 q = UInt128.DivRem(n, d, out r);
            divides = divides && q * d + r == n && r < d;
            BigInteger bn = BigInteger.Parse(n.ToString());
            texts = texts && UInt128.Parse(n.ToString()) == n && (bn / BigInteger.Parse(d.ToString())).ToString() == q.ToString();
        }

        Console.WriteLine("random " + divides + " " + texts);
    }
}
