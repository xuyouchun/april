// A named condition by a short name (using static), and by a generic type.

/* EXPECT

3
2

*/

import System;

using System;
using static Rules;

static class Rules
{
    public static Void Small<Int32 N>() where N >= 0 && N <= 10 { }
}

struct Limit<Int32 N> where N <= 5 { }

struct A<Int32 N> where Small<N> && N > 1
{
    public Int32 V { get { return N; } }
}

struct B<Int32 N> where Limit<N> && !(N == 0)
{
    public Int32 V { get { return N; } }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(new A<3>().V);
        Console.WriteLine(new B<2>().V);
    }
}
