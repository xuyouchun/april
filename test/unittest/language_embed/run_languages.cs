// Programs that have the code of languages that are written in April: it is translated to C# at the compile, and runs.

/* EXPECT

20
14
9000000000
hello world
6
(7)

*/

import System;

using System;

class Program
{
    static Int64 Twice(Int64 value) => value * 2;

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(``calc 1 + 22 - 3);
        Console.WriteLine(<%calc 2 * (3 + 4) %>);
        Console.WriteLine(``cc 3000000000 * 3);
        Console.WriteLine(<%words hello world %>);
        Console.WriteLine(Twice(<%calc 9 / 3 %>));
        Console.WriteLine("(" + <%calc 7 %> + ")");
    }
}
