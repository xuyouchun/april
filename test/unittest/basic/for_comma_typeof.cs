// The increase of a for statement can be many expressions (a++, b--); typeof(T) == typeof(X) in a generic method is not a constant (a void method
// that returns in the branch has its return at the end too).

/* EXPECT

70
4 70 11
12
f
done
d
f
done

*/

import System;

using System;
using System.Runtime;

class Program
{
    static void Show<T>(T x)
    {
        if (typeof(T) == typeof(Double))
        {
            Console.WriteLine("d");
            return;
        }

        Console.WriteLine("f");
    }

    static void Quiet<T>(T[] y, Int32 n)
    {
        if (typeof(T) == typeof(Double))
            return;

        for (Int32 k = 0; k < n; k++)
            y[k] = y[0];
    }

    [EntryPoint]
    public static void Main()
    {
        Int32 s = 0;
        for (Int32 i = 0, j = 10; i < j; i++, j--)
            s += i * j;

        Console.WriteLine(s);

        Int32 a = 0, b = 100, c = 0;
        for (a = 1, c = 5; a < 4; a++, b -= 10)
            c += a;

        Console.WriteLine(a + " " + b + " " + c);

        Double[] x = new Double[4];
        Double[] y = new Double[4];
        for (Int32 k = 0; k < 4; k++)
        {
            x[k] = k;
            y[k] = 2;
        }

        Ptr<Double> p = Ptr.AddressOf(x), q = Ptr.AddressOf(y);
        Ptr<Double> end = p + 4;
        Double dot = 0;
        for (; p < end; p++, q++)
            dot += p.Value * q.Value;

        Console.WriteLine(dot);

        Show<Int32>(1);
        Quiet<Int32>(new Int32[3], 3);
        Console.WriteLine("done");
        Show<Double>(1.0);
        Show<Int32>(2);
        Quiet<Double>(new Double[3], 3);
        Console.WriteLine("done");
    }
}
