// A struct (a variable) that is an argument of params Object[] is boxed: String.Format("{0}", t), G(k), G(k, 5).

/* EXPECT

1 T5
2 T5 7
1 03/09/2024 14:05:07
[09.03.2024 14:05:07 / 09.03.2024]

*/

import System;

using System;
using System.Globalization;

struct Tick : IStringable
{
    public Tick(Int64 v) { __v = v; }

    public String ToString() => "T" + __v;

    private Int64 __v;
}

class Program
{
    static String G(params Object[] args)
    {
        String text = "" + args.Length;
        for (Int32 i = 0; i < args.Length; i++)
            text = text + " " + args[i];

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        Tick k = new Tick(5);
        Console.WriteLine(G(k));
        Console.WriteLine(G(k, 7));

        DateTime t = new DateTime(2024, 3, 9, 14, 5, 7);
        Console.WriteLine(G(t));

        // {0:d} is the date of the culture: the dates are formatted (IFormattable).
        Console.WriteLine("[" + String.Format(CultureInfo.GetCultureInfo("de-DE"), "{0} / {1:d}", t, t) + "]");
    }
}
