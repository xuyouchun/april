// The languages of lib.cs make nodes: the lines that this program writes are those of test_syntax_node.py.

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Double a = 2;
        Double b = 3;
        Double c = 2;
        Console.WriteLine(<%pw a %>);
        Console.WriteLine(<%pw a ^ b %>);
        Console.WriteLine(<%pw a ^ b ^ c %>);
        Int32 x = 4;
        Int32 y = 5;
        Console.WriteLine(<%pm x y %>);
        Console.WriteLine(<%pt x %>);
    }
}
