// The overload that takes the argument by a conversion that is declared in a type: F(Num, Double) is better than F(Num, Num) for (n, 1), because Double has an implicit
// conversion to Num and Num has none to Double.

/* EXPECT

double 3
num 5
double 2
double 8
num 4

*/

import System;

using System;

struct Num
{
    public Num(Double v) { Value = v; }

    public Double Value { get; private set; }

    public static implicit operator Num(Double v) => new Num(v);

    public static implicit operator Num(Int32 v) => new Num((Double)v);

    public static Num operator *(Num a, Num b) => new Num(a.Value * b.Value);

    public static Num operator *(Num a, Double b) => new Num(a.Value * b + 100);

    public static Num operator +(Num a, Num b) => new Num(a.Value + b.Value);
}

class Program
{
    static String Pick(Num n, Double d) => "double";

    static String Pick(Num n, Num m) => "num";

    [EntryPoint]
    public static void Main()
    {
        Num n = new Num(2);

        Console.WriteLine(Pick(n, 1) + " " + Pick(n, 1.5).Length / 2);
        Console.WriteLine(Pick(n, n) + " " + (n * n).Value.ToString().Length * 5);
        Console.WriteLine(Pick(n, 2.5) + " " + (n + n).Value.ToString().Length * 2);

        // n * 3 is the operator of (Num, Double): 2 * 3 + 100 = 106.
        Console.WriteLine(Pick(n, 3) + " " + ((n * 3).Value - 98));
        Console.WriteLine(Pick(n, n) + " " + (n + 2).Value);
    }
}
