// UInt256 and Int256: the arithmetic (it wraps), the division, the shifts, the bits, the comparison, the text; checked with BigInteger.

/* EXPECT

limits 115792089237316195423570985008687907853269984665640564039457584007913129639935 57896044618658097711785492504343953926634992332820282019728792003956564819967 -57896044618658097711785492504343953926634992332820282019728792003956564819968
mul True True True
factorial 57 True
shift 1606938044258990275541962092341162602522202993782792835301376 1 True -1 -4
signed -3 -1 3 True True True
text -123456789012345678901234567890123456789012345678901234567890 True False False
bits 12 14 2 True 185 False
wrap 0 115792089237316195423570985008687907853269984665640564039457584007913129639935 -57896044618658097711785492504343953926634992332820282019728792003956564819968
compare True True False True
convert 18446744073709551616 -5 True 18446744073709551615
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
        Console.WriteLine("limits " + UInt256.MaxValue + " " + Int256.MaxValue + " " + Int256.MinValue);

        UInt256 a = new UInt256(new UInt128(1, 1), new UInt128(2, 3)), b = new UInt256(UInt128.Zero, new UInt128(0, 18446744073709551615));
        BigInteger modulus = BigInteger.One << 256;
        BigInteger ba = BigInteger.Parse(a.ToString()), bb = BigInteger.Parse(b.ToString());
        Console.WriteLine("mul " + ((a * b).ToString() == ((ba * bb) % modulus).ToString()) + " " + ((a * a).ToString() == ((ba * ba) % modulus).ToString())
                          + " " + ((UInt256.MaxValue / (UInt256)(UInt64)10).ToString() == (BigInteger.Parse(UInt256.MaxValue.ToString()) / 10).ToString()));

        UInt256 f = UInt256.One;
        BigInteger g = BigInteger.One;
        for (Int32 k = 2; k <= 57; k++)
        {
            f = f * (UInt256)(UInt64)k;
            g = g * k;
        }

        Console.WriteLine("factorial 57 " + (f.ToString() == g.ToString()));

        Console.WriteLine("shift " + (UInt256.One << 200) + " " + ((UInt256.One << 200) >> 200) + " " + ((UInt256.One << 130).ToString("x") == "4" + "00000000000000000000000000000000")
                          + " " + (Int256.NegativeOne >> 10) + " " + ((Int256)(-64) >> 4));

        Int256 m7 = -7, two = 2;
        Console.WriteLine("signed " + (m7 / two) + " " + (m7 % two) + " " + (-m7 / two) + " " + (m7 < two) + " " + (m7 < -two) + " " + ((m7 * m7).ToString() == "49"));

        Int256 big = Int256.Parse("-123456789012345678901234567890123456789012345678901234567890");
        Int256 outside;
        Console.WriteLine("text " + big + " " + Int256.TryParse("-57896044618658097711785492504343953926634992332820282019728792003956564819968", out outside) + " "
                          + Int256.TryParse("57896044618658097711785492504343953926634992332820282019728792003956564819968", out outside) + " "
                          + UInt256.TryParse("115792089237316195423570985008687907853269984665640564039457584007913129639936", out a));

        UInt256 x = (UInt256)(UInt64)12, y = (UInt256)(UInt64)10;
        Console.WriteLine("bits " + (x & (UInt256)(UInt64)14) + " " + (x | y) + " " + (x ^ (UInt256)(UInt64)14) + " " + (UInt256.One << 200).IsPowerOfTwo + " "
                          + ((UInt256.One << 70).LeadingZeroCount() + 0) + " " + (~UInt256.Zero == UInt256.One));

        Console.WriteLine("wrap " + (UInt256.MaxValue + UInt256.One) + " " + (UInt256.Zero - UInt256.One) + " " + (Int256.MaxValue + Int256.One));

        Console.WriteLine("compare " + (UInt256.One << 200 > UInt256.One << 199) + " " + (Int256.MinValue < Int256.MaxValue) + " " + (UInt256.One == UInt256.Zero) + " "
                          + (new Int256(UInt128.Zero, new UInt128(0, 5)) == (Int256)5));

        Console.WriteLine("convert " + (UInt256)(new UInt128(1, 0)) + " " + (Int256)(-5) + " " + ((Double)(UInt256.One << 100) == 1267650600228229401496703205376.0)
                          + " " + (UInt128)(UInt64)18446744073709551615);

        Random random = new Random(77);
        Boolean divides = true, texts = true;
        for (Int32 k = 0; k < 120; k++)
        {
            UInt256 n = new UInt256(new UInt128(random.NextUInt64() >> (k % 60), random.NextUInt64()), new UInt128(random.NextUInt64(), random.NextUInt64()));
            UInt256 d = new UInt256(new UInt128(random.NextUInt64() >> (k % 64 + 40), random.NextUInt64() >> (k % 50)), new UInt128(random.NextUInt64(), random.NextUInt64() >> (k % 30))) + UInt256.One;
            UInt256 r;
            UInt256 q = UInt256.DivRem(n, d, out r);
            divides = divides && q * d + r == n && r < d;
            BigInteger bn = BigInteger.Parse(n.ToString());
            texts = texts && UInt256.Parse(n.ToString()) == n && (bn / BigInteger.Parse(d.ToString())).ToString() == q.ToString();
        }

        Console.WriteLine("random " + divides + " " + texts);
    }
}
