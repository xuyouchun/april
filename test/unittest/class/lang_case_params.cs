
// The parameter `case` of the languages that have contextual words (docs/lang-params.md): with `insensitive` the words record, extension, dynamic and
// the ones of lm are read without the case of their letters (the text of a name is the one that the code has: the type is called Point).

/* EXPECT

Point { X = 1, Y = 2 }
x1
d5
lm 6
lm 6

*/

import System;

using System;
using System.Collections;
using System.Runtime.Dynamic;
using System.Threading.Loom;
using language records(case: insensitive);
using language extensions(case: insensitive);
using language dynamic(case: insensitive);
using language lm(case: insensitive);
using language csharp;

RECORD Point(Int32 X, Int32 Y);

public static class StringExt
{
    EXTENSION(String s)
    {
        public String Tag() => "x" + s.Length;
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Point p = new Point(1, 2);
        Console.WriteLine(p);

        String s = "a";
        Console.WriteLine(s.Tag());

        DYNAMIC d = 5;
        Console.WriteLine("d" + d);

        Int32[] xs = new Int32[] { 1, 2, 3 };
        Console.WriteLine("lm " + <%lm PAR xs | SUM %>);
        Console.WriteLine("lm " + <%lm(case: insensitive) PAR xs | Sum %>);
    }
}
