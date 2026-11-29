// A Char is compared with a number: it is the number (the virtual machine compared only two Chars, a number and a Char were an error of the machine).

/* EXPECT

True False True True False
True True False
True False

*/

import System;

using System;

class Program
{
    static Boolean Quote(Int32 x) { return x == '"' || x == '\\' || x < ' '; }

    static Boolean Wide(Int32 x) { return x < 0x20 || x == 0x7F || x == 0x2028 || x == '"' || x == '\\'; }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Quote(34) + " " + Quote(65) + " " + Wide(34) + " " + Wide(0x2028) + " " + Wide(65));

        Char c = 'b';
        Int64 big = 98;
        UInt8 byteValue = 98;
        Console.WriteLine((c == big) + " " + (byteValue == c) + " " + (c > 100));
        Console.WriteLine((c >= 98 && c <= 98L) + " " + (99 <= c));
    }
}
