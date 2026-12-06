// Rules that are extended with `$+`: see lib.cs. The lines that it writes are those of test_pattern_extend.py.

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(<%pa x %>);
        Console.WriteLine(<%pa 5 %>);
        Console.WriteLine(<%pb x %>);
        Console.WriteLine(<%pc x %>);
        Console.WriteLine(<%pc 5 %>);
        Console.WriteLine(<%pe x %>);
        Console.WriteLine(<%pe ( x ) %>);
        Console.WriteLine(<%pg x %>);
        Console.WriteLine(<%pg x y %>);
    }
}
