// A string literal keeps a surrogate that has no pair (the strings are UTF-16; the assembly keeps them as the three bytes of the value).

/* EXPECT

3 55296 56320
True False
2 128512
1 55357

*/

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String lone = "a\uD800b";
        String low = "\uDC00";
        Console.WriteLine(lone.Length + " " + (Int32)lone[1] + " " + (Int32)low[0]);
        Console.WriteLine(Char.IsHighSurrogate(lone[1]) + " " + Char.IsLowSurrogate(lone[1]));

        // A pair is one character.
        String pair = "😀";
        Console.WriteLine(pair.Length + " " + System.Text.Rune.GetRuneAt(pair, 0).Value);
        Console.WriteLine("\uD83D".Length + " " + (Int32)"\uD83D"[0]);
    }
}
