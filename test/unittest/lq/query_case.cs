
// The case of the words of lq is a parameter of the language (docs/lang-params.md): `sensitive` in cs, `insensitive` where the code is written in a
// language that does not tell the case of its words. A block (<%lq(case: insensitive) ... %>), an expression (``lq(case: insensitive) ...), and the
// head of a file (using language lq(case: insensitive)) say it. The words of the host (from, in, where) are read by the host, the words of lq (select,
// orderby, descending, by, group, let, join, on, equals, into) are the ones that the parameter changes.

/* EXPECT

12
12
17
6 4 2
12
12

*/

import System;

using System;
using System.Collections;
using System.Linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] xs = new Int32[] { 1, 2, 3 };

        // A block that says it.
        Console.WriteLine((<%lq(case: insensitive) from x in xs SELECT x * 2 %>).Sum());

        // An expression that says it.
        Console.WriteLine((``lq(case: insensitive) from x in xs Select x * 2).Sum());

        // The words of a query that is in a query: the one inside has the case of the one that has it.
        Console.WriteLine((<%lq(case: insensitive) from x in xs where x > 1 SELECT (<%lq from y in xs SELECT y * x %>).Count() * x + 1 %>).Sum());

        // Many words.
        String line = "";
        foreach (Int32 v in <%lq(case: insensitive) from x in xs ORDERBY x DESCENDING Select x * 2 %>)
            line += v + " ";
        Console.WriteLine(line.Trim());

        // The same block without the parameter: the words are cs's.
        Console.WriteLine((<%lq from x in xs select x * 2 %>).Sum());
        Console.WriteLine((<%lq(case: sensitive) from x in xs select x * 2 %>).Sum());
    }
}
