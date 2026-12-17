// The language ranges: ^1 is an index counted from the end, 1..3 a range of the items. They are values (Index, Range) and the arguments of an
// index: arrays, strings, lists and Spans have them, a type that has Length (or Count) and an indexer of Int32 takes an Index, a type that
// has the method Slice(start, count), or an indexer of a Range, takes a range.

/* EXPECT

values ^1 1..3 ^0 0..^0
equals True False
array 5 4 3
assign 1 2 3 4 90
compound 1 2 3 14 91
list 30 20
list assign 10 20 77
variable 4 3
string o ell lo
open 2..^0 0..3 0..^0
hat ^2..^1
expression 4 2
bag 4 30
bag slice 2 20 30
window 3 4
window range 2 20
span 5 2 3
slice twice 1 5
foreach 20 30 40
argument 1
twice evaluated once 1

*/

import System;

using System;
using System.Collections;
using language ranges;
using language csharp;

// A type of the code: Count and an indexer of Int32 (an Index is taken), and the method Slice (a range is taken).
class Bag
{
    private Int32[] __items;

    public Bag(Int32[] items) { __items = items; }

    public Int32 Count => __items.Length;

    public Int32 this[Int32 index]
    {
        get { return __items[index]; }
        set { __items[index] = value; }
    }

    public Bag Slice(Int32 start, Int32 length)
    {
        Int32[] part = new Int32[length];
        for (Int32 k = 0; k < length; k++)
            part[k] = __items[start + k];

        return new Bag(part);
    }
}

// A type that takes the position itself: the indexers of an Index and of a Range.
struct Window
{
    private Int32[] __items;

    public Window(Int32[] items) { __items = items; }

    public Int32 this[Index index]
    {
        get { return __items[index.GetOffset(__items.Length)] * 10; }
    }

    public Int32 this[Range range]
    {
        get
        {
            Int32 offset, count;
            range.GetOffsetAndLength(__items.Length, out offset, out count);
            return count * 10;
        }
    }
}

class Program
{
    static Int32 calls = 0;

    static Int32[] Make()
    {
        calls++;
        return new Int32[] { 1, 2, 3 };
    }

    static Int32 Sum(Int32[] items)
    {
        Int32 sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += items[k];

        return sum;
    }

    [EntryPoint]
    public static void Main()
    {
        Index last = ^1;
        Range middle = (1..3);
        Console.WriteLine("values " + last + " " + middle + " " + Index.End + " " + Range.All);
        Console.WriteLine("equals " + (last == Index.FromEnd(1)) + " " + (middle == (1..4)));

        Int32[] a = new Int32[] { 1, 2, 3, 4, 5 };
        Console.WriteLine("array " + a[^1] + " " + a[^2] + " " + a[^3]);

        a[^1] = 90;
        Console.WriteLine("assign " + a[0] + " " + a[1] + " " + a[2] + " " + a[3] + " " + a[4]);

        a[^2] += 10;
        a[^1]++;
        Console.WriteLine("compound " + a[0] + " " + a[1] + " " + a[2] + " " + a[3] + " " + a[4]);

        List<Int32> list = new List<Int32> { 10, 20, 30 };
        Console.WriteLine("list " + list[^1] + " " + list[^2]);
        list[^1] = 77;
        Console.WriteLine("list assign " + list[0] + " " + list[1] + " " + list[2]);

        Index i = ^2;
        Range r = (1..3);
        Int32[] b = new Int32[] { 1, 2, 3, 4, 5 };
        Console.WriteLine("variable " + b[i] + " " + (b[r].Length + 1));

        String s = "hello";
        Console.WriteLine("string " + s[^1] + " " + s[1..4] + " " + s[^2..]);

        Console.WriteLine("open " + (2..) + " " + (..3) + " " + (..));
        Console.WriteLine("hat " + (^2..^1));

        Int32 n = 5;
        Console.WriteLine("expression " + b[^(n - 3)] + " " + b[1..(n - 2)].Length);

        Bag bag = new Bag(new Int32[] { 10, 20, 30, 40 });
        Console.WriteLine("bag " + bag[^1] / 10 + " " + bag[^2]);

        Bag part = bag[1..3];
        Console.WriteLine("bag slice " + part.Count + " " + part[0] + " " + part[^1]);

        Window window = new Window(new Int32[] { 1, 2, 3, 4 });
        Console.WriteLine("window " + window[^2] / 10 + " " + window[^1] / 10);
        Console.WriteLine("window range " + window[1..3] / 10 + " " + window[..2]);

        Span<Int32> span = new Int32[] { 1, 2, 3, 4, 5 };
        Console.WriteLine("span " + span[^1] + " " + span[1..3].Length + " " + span[1..3][1]);

        Int32[] c = new Int32[] { 1, 2, 3, 4, 5 };
        Int32[] inner = c[1..4][..2];
        Console.WriteLine("slice twice " + inner[0] / 2 + " " + c[^1]);

        Int32[] source = new Int32[] { 10, 20, 30, 40, 50 };
        foreach (Int32 item in source[1..^1])
            Console.Write((item == 20? "foreach " : " ") + item);

        Console.WriteLine();

        Console.WriteLine("argument " + Sum(new Int32[] { 1, 2, 3, 4 }[1..3]) / 5);

        // The array that a call makes is evaluated once.
        Int32 value = Make()[^1];
        Console.WriteLine("twice evaluated once " + calls);
    }
}
