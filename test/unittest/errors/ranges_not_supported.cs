/* EXPECT_ERROR it has no indexer of an Index, and no Length or Count */
import System;
using System;
using language csharp; using language ranges;

class Shelf
{
    public Int32 this[Int32 index] => index;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Shelf shelf = new Shelf();
        Int32 x = shelf[^1];
    }
}
