// A value (a number, a Boolean, a Char, a struct) is tested by is / as and by a type pattern of a switch: it is boxed, the
// test is made on the box. (It was a crash: the value was taken as an object.)

/* EXPECT

True False True
o
big9
d
9
True
4
False
True True
case 4
case struct

*/

import System;

using System;

class Holder { public Int32 X; }
struct Point { public Int32 X; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 9;
        Console.WriteLine((x is Int32) + " " + (x is Int64) + " " + (x is Object));

        if (x is Object o)
            Console.WriteLine("o");

        switch (x)
        {
            case Int32 n when n > 5:
                Console.WriteLine("big" + n);
                break;
        }

        switch (x)
        {
            case Int64 m:
                Console.WriteLine("long");
                break;
            default:
                Console.WriteLine("d");
                break;
        }

        if (x is Int32 v)
            Console.WriteLine(v);

        Point p = new Point();
        p.X = 4;
        Console.WriteLine(p is Point);

        if (p is Point q)
            Console.WriteLine(q.X);

        Console.WriteLine(p is Holder);

        Boolean b = true;
        Char c = (Char)65;
        Console.WriteLine((b is Boolean) + " " + (c is Char));

        switch (p)
        {
            case Point r when r.X == 4:
                Console.WriteLine("case " + r.X);
                break;
        }

        Object boxed = p;
        switch (boxed)
        {
            case Point s:
                Console.WriteLine("case struct");
                break;
        }
    }
}
