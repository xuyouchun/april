// UInt<Size> and Int<Size>: the operations that give a number of another width (WideMul, WideAdd, Concat). The results are compared with BigInteger.

/* EXPECT

281474943156225 16 95 -100 4611686018427387904 256
all equal

*/

import System;

using System;
using System.Numerics;

class Program
{
    static BigInteger Make(Random rnd, Int32 bits)
    {
        BigInteger value = 0;
        for (Int32 k = 0; k < (bits + 31) / 32; k++)
            value = (value << 32) + (BigInteger)(UInt32)rnd.NextUInt64();

        return value % BigInteger.Pow(2, bits);
    }

    static Int32 Check<Int32 N>(Random rnd, Int32 rounds) where N >= 1 and N <= 32768
    {
        Int32 bad = 0;

        for (Int32 k = 0; k < rounds; k++)
        {
            BigInteger ba = Make(rnd, N), bb = Make(rnd, N);
            UInt<N> a = UInt<N>.Parse(ba.ToString()), b = UInt<N>.Parse(bb.ToString());

            if (a.WideMul(b).ToString() != (ba * bb).ToString() || a.WideAdd(b).ToString() != (ba + bb).ToString())
                bad++;

            // The signed numbers: the bits are the ones of a number of the width.
            BigInteger sa = ba >= BigInteger.Pow(2, N - 1)? ba - BigInteger.Pow(2, N) : ba;
            BigInteger sb = bb >= BigInteger.Pow(2, N - 1)? bb - BigInteger.Pow(2, N) : bb;
            Int<N> x = Int<N>.Parse(sa.ToString()), y = Int<N>.Parse(sb.ToString());

            if (x.WideMul(y).ToString() != (sa * sb).ToString() || x.WideAdd(y).ToString() != (sa + sb).ToString())
                bad++;

            if (a.Concat(b).ToString() != (ba * BigInteger.Pow(2, N) + bb).ToString())
                bad++;
        }

        return bad;
    }

    [EntryPoint]
    public static void Main()
    {
        UInt<24> a = (UInt<24>)16777215;
        Console.WriteLine(a.WideMul(a).ToString() + " " + ((UInt<4>)15).WideAdd((UInt<4>)1).ToString() + " " + ((UInt<4>)5).Concat((UInt<4>)15).ToString()
                + " " + ((Int<8>)(-10)).WideMul((Int<8>)10).ToString() + " " + Int<32>.MinValue.WideMul(Int<32>.MinValue).ToString()
                + " " + ((UInt<8>)16).WideMul((UInt<8>)16).ToString());

        Random rnd = new Random(97531);
        Int32 bad = Check<1>(rnd, 10) + Check<7>(rnd, 10) + Check<8>(rnd, 10) + Check<24>(rnd, 10) + Check<63>(rnd, 10) + Check<64>(rnd, 10)
                + Check<65>(rnd, 10) + Check<100>(rnd, 10) + Check<128>(rnd, 10) + Check<300>(rnd, 6);

        Console.WriteLine(bad == 0? "all equal" : "different: " + bad);
    }
}
