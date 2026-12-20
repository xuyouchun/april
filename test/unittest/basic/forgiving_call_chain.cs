// x.F()!.G(); and x!.F()!.G(); as statements: the value of F() is the object of G, nothing is left on the stack.

/* EXPECT
F
F
F
G
*/

import System;

using System;

class A
{
    public A? Next;

    public A? Get() { return this; }

    public void F() { Console.WriteLine("F"); }
    public void G() { Console.WriteLine("G"); }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        A? x = new A();
        x!.F();
        x.Get()!.F();
        x!.Get()!.F();
        x.Get()!.G();
    }
}
