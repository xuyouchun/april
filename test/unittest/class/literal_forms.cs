// The forms of the language literals: with `using language literals;` they are read, as the project of the library has them.

/* EXPECT

a 5
C:\dir
raw "text"
*/

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 5;
        Console.WriteLine($"a {x}");
        Console.WriteLine(@"C:\dir");
        Console.WriteLine("""raw "text" """.Trim());
    }
}
