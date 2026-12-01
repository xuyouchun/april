// A program that uses the generic types of a library that have expressions of params as arguments.

import System;
import lib;

using System;
using lib.Geo;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Region<5> s;
        Console.WriteLine(s.Outer.Sum + " " + s.Inner.Sum);

        // The same types as the library has: Pair<5, 11> is the type of the field.
        Pair<5, 11> p = s.Outer;
        Console.WriteLine(p.Sum);

        Console.WriteLine(Util.Total<2>());

        Own<3> own = Own<3>.Make(4).Twice();
        Console.WriteLine(own.V);

        // The fields of a generic type of a library.
        Gen<Int32> g;
        g.V = 7;
        g.Count = 2;
        Gen<String> h;
        h.V = "text";
        Console.WriteLine(g.V + g.Count + " " + h.V);
    }
}
