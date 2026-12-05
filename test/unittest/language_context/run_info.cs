// The context of a block: the file, the form, the name of the language, the place of the code, the names that are made.

/* EXPECT

run_info.cs Block ctxinfo 23:36-23:43 last 23:41 __t1 __t2 [ a b c ]
run_info.cs Flag ctxinfo 24:36-24:42 last 24:40 __t3 __t4 [ aa bb]
lines: run_info.cs Block ctxinfo 26:22-28:9 last 28:6 __t5 __t6 [ x
     y
     zz ]
plain

*/

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(<%ctxinfo a b c %>);
        Console.WriteLine(``ctxinfo aa bb);
        Console.WriteLine("lines: " +
            <%ctxinfo x
     y
     zz %>);
        Console.WriteLine(<%plain a %>);
    }
}
