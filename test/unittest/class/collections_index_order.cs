// The initializer of an index ([key] = value) is the same when the language of the collections is before the one of cs.

/* EXPECT

3
7 1

*/

import System;

using System;
using System.Collections;
using language collections; using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var d = new Dictionary<String, Int32> { ["a"] = 1, ["b"] = 2 };
        Console.WriteLine(d["a"] + d["b"]);

        var e = new Dictionary<Int32, Int32> { [5] = 7, { 6, 1 } };
        Console.WriteLine(e[5] + " " + e[6]);
    }
}
