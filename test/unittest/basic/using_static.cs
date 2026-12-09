// using static T; : the static members of the type are names of the code: Abs(x), PI, Parse(..). A name of the code wins over them.

/* EXPECT

3
3.14
True
10
local

*/

import System;

using System;
using static System.Math;
using static System.Int32;

class Program
{
    static String Abs(String s) => "local";

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Abs(-3));
        Console.WriteLine(Round(PI, 2));
        Console.WriteLine(Max(1, 2) == 2);
        Console.WriteLine(Parse("10"));
        Console.WriteLine(Abs("x"));
    }
}
