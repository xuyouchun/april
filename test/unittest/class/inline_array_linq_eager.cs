// The operations of LINQ that are done at once read an inline array where it is (no copy), and an extension method can take a struct by ref (this ref P p).

/* EXPECT

15 5 1 5 3
3 True True True
5 3 True 120
30 5 3
4 2.5
8
8
True

*/

import System;

using System;
using System.Linq;

struct P { public Int32 X; }

static class PExt
{
    public static Int32 Twice(this ref P p) { p.X *= 2; return p.X; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 arr[] = { 5, 1, 4, 2, 3 };
        Console.WriteLine(arr.Sum() + " " + arr.Count() + " " + arr.Min() + " " + arr.Max() + " " + arr.Average());
        Console.WriteLine(arr.Count(v => v > 2) + " " + arr.Any() + " " + arr.Any(v => v > 4) + " " + arr.All(v => v > 0));
        Console.WriteLine(arr.First() + " " + arr.Last() + " " + arr.Contains(4) + " " + arr.Aggregate((a, b) => a * b));
        Console.WriteLine(arr.Sum(v => v * 2) + " " + arr.ToList().Count + " " + arr.Where(v => v > 2).Count());

        Double d[2] = { 1.5, 2.5 };
        Console.WriteLine(d.Sum() + " " + d.Max());

        P p = new P();
        p.X = 4;
        Console.WriteLine(p.Twice());
        Console.WriteLine(p.X);

        Console.WriteLine(arr.Sum() == 15);
    }
}
