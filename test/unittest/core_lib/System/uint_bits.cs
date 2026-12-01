// UInt<Size>: an unsigned integer of any width. The results of the operations are compared with the ones of BigInteger (reduced to the width).

/* EXPECT

24 16777215 0 1 100
3 2 340282366920938463463374607431768211455
1606938044258990275541962092341162602522202993782792835301376
FF 1010 True
1 7 8 24 63 64 65 100 128 255 256 1000
all equal

*/

import System;

using System;
using System.Numerics;

class Program
{
    static BigInteger Mod2(BigInteger value, BigInteger modulus)
    {
        BigInteger r = value % modulus;
        return r < 0? r + modulus : r;
    }

    // A number of the width: the edges are often taken.
    static BigInteger Random2(Random rnd, Int32 bits, BigInteger modulus)
    {
        Int32 pick = rnd.Next(8);
        if (pick == 0)
            return 0;

        if (pick == 1)
            return modulus - 1;

        if (pick == 2)
            return 1;

        BigInteger value = 0;
        for (Int32 k = 0; k < (bits + 31) / 32; k++)
            value = (value << 32) + (BigInteger)(UInt32)rnd.NextUInt64();

        // The numbers that are short too: the upper bits are cleared.
        if (pick == 3)
            value = value >> rnd.Next(bits);

        return Mod2(value, modulus);
    }

    // The number of the results that are different from the ones of BigInteger.
    static Int32 Check<Int32 N>(Random rnd, Int32 rounds) where N >= 1 and N <= 65536
    {
        BigInteger modulus = BigInteger.Pow(2, N);
        Int32 bad = 0;

        for (Int32 k = 0; k < rounds; k++)
        {
            BigInteger ba = Random2(rnd, N, modulus), bb = Random2(rnd, N, modulus);
            UInt<N> a = UInt<N>.Parse(ba.ToString()), b = UInt<N>.Parse(bb.ToString());

            if (a.ToString() != ba.ToString() || (a + b).ToString() != Mod2(ba + bb, modulus).ToString())
                bad++;

            if ((a - b).ToString() != Mod2(ba - bb, modulus).ToString() || (a * b).ToString() != Mod2(ba * bb, modulus).ToString())
                bad++;

            if (bb != 0)
            {
                if ((a / b).ToString() != (ba / bb).ToString() || (a % b).ToString() != (ba % bb).ToString())
                    bad++;
            }

            Int32 shift = rnd.Next(N + 2);
            if ((a << shift).ToString() != Mod2(ba * BigInteger.Pow(2, shift), modulus).ToString() || (a >> shift).ToString() != (ba >> shift).ToString())
                bad++;

            if ((a & b).ToString() != (ba & bb).ToString() || (a | b).ToString() != (ba | bb).ToString() || (a ^ b).ToString() != (ba ^ bb).ToString())
                bad++;

            if ((~a).ToString() != (modulus - 1 - ba).ToString() || (-a).ToString() != Mod2(-ba, modulus).ToString())
                bad++;

            if ((a < b) != (ba < bb) || (a == b) != (ba == bb) || a.CompareTo(b) != (ba < bb? -1 : (ba == bb? 0 : 1)))
                bad++;

            UInt<N> parsed;
            if (!UInt<N>.TryParse(a.ToString("X"), 16, out parsed) || parsed != a)
                bad++;
        }

        return bad;
    }

    [EntryPoint]
    public static void Main()
    {
        UInt<24> a = (UInt<24>)16777215;
        UInt<24> b = (UInt<24>)1;
        Console.WriteLine(UInt<24>.Bits + " " + a.ToString() + " " + (a + b).ToString() + " " + (a - a + b).ToString() + " "
                + ((UInt<24>)10 * (UInt<24>)10).ToString());

        UInt<100> q = (UInt<100>)22;
        UInt<128> m = UInt<128>.MaxValue;
        Console.WriteLine((q / (UInt<100>)7).ToString() + " " + (q % (UInt<100>)5).ToString() + " " + m.ToString());

        UInt<256> p = (UInt<256>)1 << 200;
        Console.WriteLine(p.ToString());

        UInt<8> x = (UInt<8>)255;
        UInt<4> y = (UInt<4>)10;
        Console.WriteLine(x.ToString("X") + " " + y.ToString("B") + " " + (UInt<24>.Parse("123") == (UInt<24>)123));

        Random rnd = new Random(12345);
        Int32 bad = 0;
        bad += Check<1>(rnd, 12);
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

        Console.WriteLine("1 7 8 24 63 64 65 100 128 255 256 1000");
        Console.WriteLine(bad == 0? "all equal" : "different: " + bad);
    }
}
