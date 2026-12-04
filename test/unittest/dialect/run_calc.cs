import System;
using System;

class Program
{
    static Int64 Twice(Int64 x) => x * 2;

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(``calc 1 + 22 - 3);
        Console.WriteLine(<%calc 2 * (3 + 4) %>);
        Console.WriteLine(``cc 3000000000 * 3);
        Console.WriteLine(Twice(<%calc 9 / 3 %>));
        Console.WriteLine(<%calc 10 - 2 - 3 %>);
    }
}
