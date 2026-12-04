// A call of a local function that is an argument of another call of the same function (f(f(x))), in a function that uses variables of the method:
// the inner call has the environment that the outer one made.

/* EXPECT

twice 21
three 31
method 22
lambda 21

*/

import System;

using System;

class Program
{
    static String Twice()
    {
        Int32 k = 10;
        Int32 Plus(Int32 x) { return x + k; }
        Int32 Twice(Int32 x) { return Plus(Plus(x)); }
        return "" + Twice(1);
    }

    static String Three()
    {
        Int32 k = 10;
        Int32 Plus(Int32 x) { return x + k; }
        Int32 Three(Int32 x) { return Plus(Plus(Plus(x))); }
        return "" + Three(1);
    }

    static String Method()
    {
        Int32 k = 10;
        Int32 Plus(Int32 x) { return x + k; }
        return "" + (Plus(Plus(1)) + 1);
    }

    static String InLambda()
    {
        Func<Int32> f = () =>
        {
            Int32 k = 10;
            Int32 Plus(Int32 x) { return x + k; }
            Int32 Twice(Int32 x) { return Plus(Plus(x)); }
            return Twice(1);
        };

        return "" + f();
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("twice " + Twice());
        Console.WriteLine("three " + Three());
        Console.WriteLine("method " + Method());
        Console.WriteLine("lambda " + InLambda());
    }
}
