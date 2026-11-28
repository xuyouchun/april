// BigInteger: the arithmetic, the division, the shifts and the bits, the text, the conversions, the functions; the big numbers are
// checked by what they must be (a = (a / b) * b + a % b, the text that is parsed is the same text).

/* EXPECT

factorial 30 265252859812191058636308480000000
pow 2 200 1606938044258990275541962092341162602522202993782792835301376
fib 100 354224848179261915075
neg -123456789012345678901234567890 123456789012345678901234567890 True
div 3 -3 -3 3 1 -1 -1 1
divbig 12345 12345 True
parse True True 0 -5
shift 1267650600228229401496703205376 1 -1 -3 -4294967296
bits 12 14 2 -13 -7 -4
conv 9223372036854775807 -9223372036854775808 18446744073709551615 -7 2.5E+29 1E+30
gcd 6 1 1 3 4
text ff -ff FF 1000000000 10000000000000000000000000000000000000000
compare True True False True -1
bytes 2 1 3 100000 -100000 2 -256
karatsuba True True True
division big True True True
random True True

*/

import System;

using System;
using System.Numerics;

class Program
{
    static BigInteger Factorial(Int32 n)
    {
        BigInteger r = BigInteger.One;
        for (Int32 k = 2; k <= n; k++)
            r = r * k;

        return r;
    }

    static BigInteger Fib(Int32 n)
    {
        BigInteger a = BigInteger.Zero, b = BigInteger.One;
        for (Int32 k = 0; k < n; k++)
        {
            BigInteger t = a + b;
            a = b;
            b = t;
        }

        return a;
    }

    static BigInteger RandomBig(Random random, Int32 words)
    {
        BigInteger r = BigInteger.Zero;
        for (Int32 k = 0; k < words; k++)
            r = (r << 32) + (Int64)(random.NextUInt64() >> 32);

        return r;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("factorial 30 " + Factorial(30));
        Console.WriteLine("pow 2 200 " + BigInteger.Pow(2, 200));
        Console.WriteLine("fib 100 " + Fib(100));

        BigInteger big = BigInteger.Parse("-123456789012345678901234567890");
        Console.WriteLine("neg " + big + " " + (-big) + " " + (BigInteger.Abs(big) == -big));

        // The sign of the quotient and of the remainder: as the other integers have it.
        Console.WriteLine("div " + (BigInteger)7 / 2 + " " + (BigInteger)(-7) / 2 + " " + (BigInteger)7 / (-2) + " " + (BigInteger)(-7) / (-2) + " "
                          + (BigInteger)7 % 2 + " " + (BigInteger)(-7) % 2 + " " + (BigInteger)(-7) % (-2) + " " + (BigInteger)7 % (-2));

        BigInteger q = BigInteger.Parse("1234567890123456789012345678901234567890") / BigInteger.Parse("100000000000000000000000000000000000");
        Console.WriteLine("divbig " + (q * 1000000000 / 1000000000) + " " + (BigInteger.Parse("12345") * 1) + " " +
                          ((BigInteger.Parse("1234567890123456789012345678901234567890") / 12345) * 12345 + BigInteger.Parse("1234567890123456789012345678901234567890") % 12345
                              == BigInteger.Parse("1234567890123456789012345678901234567890")));

        BigInteger p1, p2;
        Console.WriteLine("parse " + BigInteger.TryParse("  +42 ", out p1) + " " + (!BigInteger.TryParse("12a", out p2)) + " " + BigInteger.Parse("0") + " " + BigInteger.Parse("-5"));

        Console.WriteLine("shift " + (BigInteger.One << 100) + " " + ((BigInteger.One << 100) >> 100) + " " + ((BigInteger)(-1) >> 5) + " " + ((BigInteger)(-5) >> 1) + " "
                          + ((BigInteger)(-1) << 32));

        BigInteger a = 12, b = 10;
        Console.WriteLine("bits " + (a & 14) + " " + (a | b) + " " + (a ^ 14) + " " + (~a) + " " + ((BigInteger)(-5) & (BigInteger)(-3)) + " " + ((BigInteger)(-4) | 0));

        Console.WriteLine("conv " + (Int64)BigInteger.Parse("9223372036854775807") + " " + (Int64)BigInteger.Parse("-9223372036854775808") + " "
                          + (UInt64)BigInteger.Parse("18446744073709551615") + " " + (Int32)(BigInteger)(-7) + " " + (Double)BigInteger.Parse("250000000000000000000000000000") + " "
                          + (Double)(BigInteger.Pow(10, 30)));

        Console.WriteLine("gcd " + BigInteger.GreatestCommonDivisor(54, 24) + " " + BigInteger.GreatestCommonDivisor(17, 5) + " "
                          + BigInteger.ModPow(2, BigInteger.Parse("1000000006"), BigInteger.Parse("1000000007")) + " " + BigInteger.ModPow(2, 3, 5)
                          + " " + BigInteger.ModPow(3, 4, 7));

        Console.WriteLine("text " + ((BigInteger)255).ToString("x") + " " + ((BigInteger)(-255)).ToString("x") + " " + ((BigInteger)255).ToString("X") + " " + BigInteger.Pow(10, 9) + " " + BigInteger.Pow(10, 40));

        Console.WriteLine("compare " + (BigInteger.Pow(2, 70) > BigInteger.Pow(2, 69)) + " " + (BigInteger.Parse("-5") < 3) + " " + (BigInteger.Parse("5") == 6) + " "
                          + (BigInteger.Pow(10, 20) == BigInteger.Parse("100000000000000000000")) + " " + BigInteger.Parse("-10").CompareTo(BigInteger.Parse("5")));

        Console.WriteLine("bytes " + new BigInteger(new UInt8[] { 2 }) + " " + (new BigInteger(new UInt8[] { 1 }).ToByteArray().Length) + " "
                          + ((BigInteger)100000).ToByteArray().Length + " " + new BigInteger(((BigInteger)100000).ToByteArray()) + " "
                          + new BigInteger(((BigInteger)(-100000)).ToByteArray()) + " " + ((BigInteger)255).ToByteArray().Length + " "
                          + new BigInteger(((BigInteger)(-256)).ToByteArray()));

        Random random = new Random(2024);
        BigInteger x = RandomBig(random, 100), y = RandomBig(random, 90), z = RandomBig(random, 100);

        // Karatsuba: (x * y) is the same as the sum of the products of the parts, and divides back.
        BigInteger xy = x * y;
        Console.WriteLine("karatsuba " + (xy / y == x) + " " + (xy % y == 0) + " " + (x * (y + z) == x * y + x * z));

        BigInteger d = RandomBig(random, 37) + 1;
        BigInteger n = RandomBig(random, 120) * 7919 + 12345;
        BigInteger quotient = n / d, remainder = n % d;
        Console.WriteLine("division big " + (quotient * d + remainder == n) + " " + (remainder >= 0 && remainder < d) + " " + ((-n) / d == -quotient && (-n) % d == -remainder));

        BigInteger text = RandomBig(random, 60);
        Console.WriteLine("random " + (BigInteger.Parse(text.ToString()) == text) + " " + (BigInteger.Parse((-text).ToString()) == -text));
    }
}
