/* EXPECT_ERROR an index from the end of an expression that does something is evaluated twice */
import System;
using System;
using language csharp; using language ranges;

class Bag
{
    public Int32 Count => 3;

    public Int32 this[Int32 index] => index;
}

class Program
{
    static Bag Make() => new Bag();

    [EntryPoint]
    public static void Main()
    {
        Int32 x = Make()[^1];
    }
}
