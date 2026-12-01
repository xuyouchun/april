// Int<Size>: a signed integer of any width. The results of the operations are compared with the ones of BigInteger (wrapped to the width).

/* EXPECT

-1 127 -128 -8388608 8388607
-3 -2 3 -4
-5
FF True False
1 2 3 7 8 24 63 64 65 100 128 255 256 1000
all equal

*/

import System;

using System;
using System.Numerics;

class Program
{
    // The value as the number of the width: from -2^(N-1) to 2^(N-1) - 1.
    static BigInteger Wrap(BigInteger value, BigInteger modulus)
    {
        BigInteger r = value % modulus;
        if (r < 0)
            r = r + modulus;

        return r >= modulus / 2? r - modulus : r;
    }

    static BigInteger Random2(Random rnd, Int32 bits, BigInteger modulus)
    {
        Int32 pick = rnd.Next(8);
        if (pick == 0)
            return 0;

        if (pick == 1)
            return modulus / 2 - 1;

        if (pick == 2)
            return -modulus / 2;

        if (pick == 3)
            return -1;

        BigInteger value = 0;
        for (Int32 k = 0; k < (bits + 31) / 32; k++)
            value = (value << 32) + (BigInteger)(UInt32)rnd.NextUInt64();

        if (pick == 4)
            value = value >> rnd.Next(bits);

        return Wrap(value, modulus);
    }

    static Int32 Check<Int32 N>(Random rnd, Int32 rounds) where N >= 1 and N <= 65536
    {
        BigInteger modulus = BigInteger.Pow(2, N);
        Int32 bad = 0;

        for (Int32 k = 0; k < rounds; k++)
        {
            BigInteger ba = Random2(rnd, N, modulus), bb = Random2(rnd, N, modulus);
            Int<N> a = Int<N>.Parse(ba.ToString()), b = Int<N>.Parse(bb.ToString());

            if (a.ToString() != ba.ToString() || (a + b).ToString() != Wrap(ba + bb, modulus).ToString())
                bad++;

            if ((a - b).ToString() != Wrap(ba - bb, modulus).ToString() || (a * b).ToString() != Wrap(ba * bb, modulus).ToString())
                bad++;

            if (bb != 0)
            {
                // The quotient is cut towards 0: the lowest value divided by -1 wraps.
                if ((a / b).ToString() != Wrap(ba / bb, modulus).ToString() || (a % b).ToString() != Wrap(ba % bb, modulus).ToString())
                    bad++;
            }

            Int32 shift = rnd.Next(N + 2);
            BigInteger power = BigInteger.Pow(2, shift);
            BigInteger floor = ba / power;
            if (ba % power != 0 && ba < 0)
                floor = floor - 1;

            if ((a << shift).ToString() != Wrap(ba * power, modulus).ToString() || (a >> shift).ToString() != floor.ToString())
                bad++;

            if ((-a).ToString() != Wrap(-ba, modulus).ToString() || (~a).ToString() != Wrap(-ba - 1, modulus).ToString())
                bad++;

            if ((a & b).ToString() != Wrap(ba & bb, modulus).ToString() || (a | b).ToString() != Wrap(ba | bb, modulus).ToString()
                    || (a ^ b).ToString() != Wrap(ba ^ bb, modulus).ToString())
                bad++;

            if ((a < b) != (ba < bb) || (a == b) != (ba == bb) || (a >= b) != (ba >= bb) || a.CompareTo(b) != (ba < bb? -1 : (ba == bb? 0 : 1)))
                bad++;

            if (a.IsNegative != (ba < 0) || a.Sign != (ba < 0? -1 : (ba == 0? 0 : 1)))
                bad++;

            // The overflow of the sum.
            Boolean overflow;
            Int<N>.AddWithOverflow(a, b, out overflow);
            if (overflow != (Wrap(ba + bb, modulus) != ba + bb))
                bad++;

            Int<N>.MultiplyWithOverflow(a, b, out overflow);
            if (overflow != (Wrap(ba * bb, modulus) != ba * bb))
                bad++;
        }

        return bad;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Int<1>.MinValue.ToString() + " " + Int<8>.MaxValue.ToString() + " " + Int<8>.MinValue.ToString() + " "
                + Int<24>.MinValue.ToString() + " " + Int<24>.MaxValue.ToString());

        Int<10> a = (Int<10>)(-3);
        Int<10> b = (Int<10>)2;
        Console.WriteLine(a.ToString() + " " + (a >> 1).ToString() + " " + (a * a - b * b - b).ToString() + " " + (a / b + a % b - b).ToString());
        Console.WriteLine((a - b).ToString());

        Int<8> x = (Int<8>)(-1);
        Console.WriteLine(x.ToString("X") + " " + (Int<8>.Parse("-128") == Int<8>.MinValue) + " " + Int<8>.TryParse("128", out x));

        Random rnd = new Random(2468);
        Int32 bad = 0;
        bad += Check<1>(rnd, 12);
        bad += Check<2>(rnd, 12);
        bad += Check<3>(rnd, 12);
        bad += Check<7>(rnd, 12);
        bad += Check<8>(rnd, 12);
        bad += Check<24>(rnd, 12);
        bad += Check<63>(rnd, 12);
        bad += Check<64>(rnd, 12);
        bad += Check<65>(rnd, 12);
        bad += Check<100>(rnd, 12);
        bad += Check<128>(rnd, 12);
        bad += Check<255>(rnd, 12);
        bad += Check<256>(rnd, 12);
        bad += Check<1000>(rnd, 6);

        Console.WriteLine("1 2 3 7 8 24 63 64 65 100 128 255 256 1000");
        Console.WriteLine(bad == 0? "all equal" : "different: " + bad);
    }
}
