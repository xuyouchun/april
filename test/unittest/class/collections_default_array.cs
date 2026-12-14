// A collection expression that no type is told for is an array of its items: a receiver of a member, the value of var, what foreach reads.

/* EXPECT

2
3 5
6
7
4
b
Int32[]

*/

import System;

using System;
using System.Collections;
using System.Reflection;
using language collections; using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine([1, 2].Length);

        var a = [3, 4, 5];
        Console.WriteLine(a.Length + " " + a[2]);

        foreach (var x in [6, 7])
            Console.WriteLine(x);

        List<Int32> list = [1, 2];
        var b = [..list, 8, 9];
        Console.WriteLine(b.Length);

        var s = ["a", "b"];
        Console.WriteLine(s[1]);
        Console.WriteLine(Type.GetType(a).Name);
    }
}
