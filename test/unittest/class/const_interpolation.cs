// A string with holes whose holes are constants is a constant: a const field, the argument of an attribute. Its value is made when the program
// is compiled (the parts are put together), as `"a" + N` is.

/* EXPECT

xaby5z
xaby5z!
x-ab-
*/

import System; using language literals;

using System;

class Program
{
    const Int32 N = 5;
    const String A = "ab";
    const String S = $"x{A}y{N}z";
    const String W = $"{S}!";
    const String Raw = $"""x-{A}-""";

    [Obsolete($"{N} {A}")]
    static void Old() { }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(S);
        Console.WriteLine(W);
        Console.WriteLine(Raw);
        Old();
    }
}
