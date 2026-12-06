// An array of a class whose instance is small (an Int32 only, 4 bytes): the element of the array is a reference (8 bytes), not the size of the
// instance. The array of 3 elements was 16 bytes long, and its third element was written in the header of the next object.

/* EXPECT

x
x
x
1
2
3
6

*/

import System;

using System;

class Base
{
    public Int32 Kind;

    public Base(Int32 kind)
    {
        Kind = kind;
    }

    public virtual String Code() => "";
}

sealed class Lit : Base
{
    private Object __text;

    public Lit(Int32 kind, String text) : base(kind)
    {
        __text = text;
    }

    public override String Code() => "x";
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Base[] items = new Base[3];
        Base first = new Lit(1, "a");
        items[0] = first;
        items[1] = new Lit(2, "b");
        items[2] = new Lit(3, "c");

        for (Int32 k = 0; k < items.Length; k++)
            Console.WriteLine(items[k].Code());

        Int32 sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
        {
            Console.WriteLine(items[k].Kind);
            sum += items[k].Kind;
        }

        Console.WriteLine(sum);
    }
}
