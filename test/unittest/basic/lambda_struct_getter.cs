// A lambda that has a getter of a struct for its body, its value is dropped (Action a = () => o.Value): the struct has a place that the getter
// writes at (the native back end left its address on the stack).

/* EXPECT

12

*/

import System;

using System;

struct P { public Int32 X; public Int32 Y; }

class Box
{
    public Int32 Reads = 0;

    public P Value { get { Reads++; P p = new P(); p.X = 1; return p; } }

    public P Make() { Reads += 10; P p = new P(); p.X = 2; return p; }
}

class Program
{
    static Void Run(Action a) { a(); }

    [EntryPoint]
    public static void Main()
    {
        Box b = new Box();
        Run(() => b.Make());
        Run(() => b.Value);
        Run(() => b.Value);
        Console.WriteLine(b.Reads);
    }
}
