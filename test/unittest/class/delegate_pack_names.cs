// The System delegate typedefs have parameter names: Action / Func get arg1 .. argN (a pack of names),
// Comparison gets x, y and Predicate gets obj. A use site can still give its own names and defaults.

/* EXPECT

9
n=5
3
4
True
14
4
1

*/

import System;

using System;
using System.Collections;
using language csharp;

class Program
{
    [EntryPoint] public static void Main()
    {
        Func<Int32, Int32, Int32> sub = (a, b) => a - b;
        Console.WriteLine(sub(arg2: 1, arg1: 10));

        Action<String, Int32> show = (s, n) => Console.WriteLine(s + n);
        show(arg2: 5, arg1: "n=");

        Func<Int32> k = () => 3;
        Console.WriteLine(k());

        Comparison<Int32> cmp = (a, b) => a - b;
        Console.WriteLine(cmp(y: 1, x: 5));

        Predicate<Int32> p = v => v > 2;
        Console.WriteLine(p(obj: 3));

        Func<Int32 result, Int32 a, Int32 b = 7> mul = (a, b) => a * b;
        Console.WriteLine(mul(2));

        Action<Int32 a> one = x => Console.WriteLine(x);
        one(a: 4);

        List<Int32> l = new List<Int32> { 3, 1, 2 };
        l.Sort(cmp);
        Console.WriteLine(l[0]);
    }
}
