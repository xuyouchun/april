// A label of a case that is the name of a type alone (case String:) is the test of the type, as case String s: without the variable.

/* EXPECT

str
int
other
named
5

*/

import System;

using System;
using language csharp; using language patterns;

class Program
{
    const Int32 Five = 5;

    static String Kind(Object o)
    {
        switch (o)
        {
            case String:
                return "str";
            case Int32:
                return "int";
            default:
                return "other";
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Kind("a"));
        Console.WriteLine(Kind(1));
        Console.WriteLine(Kind(1.5));

        // A name that is a constant stays the one of a value.
        Int32 n = 5;
        switch (n)
        {
            case Five:
                Console.WriteLine("named");
                break;
        }

        Object o = 5;
        switch (o)
        {
            case Int32 v when v > 3:
                Console.WriteLine(v);
                break;
        }
    }
}
