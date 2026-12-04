import System;
using System;

class Program
{
    static Int64 Pow(Int64 a, Int64 b)
    {
        Int64 r = 1;
        for (Int64 k = 0; k < b; k++)
            r *= a;
        return r;
    }

    static Int64 Fact(Int64 a) => a <= 1 ? 1 : a * Fact(a - 1);
    static Int64 Sum(Int64[] a) { Int64 s = 0; foreach (Int64 x in a) s += x; return s; }
    static Int64 Max(Int64 a, Int64 b) => a > b ? a : b;
    static Int64 Zero() => 0;

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(``mini 2 ^ 3 ^ 2);
        Console.WriteLine(``m 5! + 1);
        Console.WriteLine(<%mini -3 + 10 %>);
        Console.WriteLine(<%mini sum [1 2 3 4] %>);
        Console.WriteLine(<%mini opt + opt 5 %>);
        Console.WriteLine(<%mini Max(2 * 3, 7) %>);
        Console.WriteLine(<%Mini.Languages.MiniLang Zero() + 1 %>);
    }
}
