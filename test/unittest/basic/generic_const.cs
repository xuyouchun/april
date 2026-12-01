// Generic params that are constants: struct Buf<T, Int32 N>, class Tag<Int64 K>. The argument is a constant (Buf<Int32, 4>), converted to the type of the
// param, so the type is one wherever it is written; the code reads the param as a value (N), the three back ends make it a constant of the instance.

/* EXPECT

4 8
7
5 9000000001
998244353 32
Buf<Int32,4>
True
-3

*/

import System;

using System;
using System.Utilities;

public struct Buf<T, Int32 N>
{
    public T First;
    public Int32 Cap { get { return N; } }
    public Int32 Twice() { return N * 2; }
}

public class Tag<Int64 K>
{
    public Int64 Value { get { return K; } }
    public static Int64 Big() { return K + 1; }
}

public class Mod<UInt32 M, UInt8 Bits>
{
    public UInt32 Modulus() { return M; }
    public Int32 Width() { return Bits; }
}

public class Neg<Int32 K>
{
    public Int32 Get() { return K; }
}

public class Program
{
    [EntryPoint]
    public static void Main()
    {
        Buf<Int32, 4> b;
        Console.WriteLine(b.Cap + " " + b.Twice());

        Buf<String, 7> c;
        Console.WriteLine(c.Cap);

        Tag<5> t = new Tag<5>();
        Console.WriteLine(t.Value + " " + Tag<9000000000>.Big());

        Mod<998244353, 32> m = new Mod<998244353, 32>();
        Console.WriteLine(m.Modulus() + " " + m.Width());

        Console.WriteLine(typeof(Buf<Int32, 4>).Name);

        // The same type wherever it is written.
        Console.WriteLine(typeof(Tag<5>) == typeof(Tag<5L>));

        Console.WriteLine(new Neg<-3>().Get());
    }
}
