// A type of a program that has as its base a type of a library that implements an interface explicitly (void I.F()): the interface method is the
// explicit one, not the public method of the same name and params.

import System;
import lib;

using System;
using lib.Calc;

class B : A { }

class D : C { }

class Program
{
    public static void Main()
    {
        I a = new B();
        Console.WriteLine(a.F());

        I b = new A();
        Console.WriteLine(b.F());

        I c = new D();
        Console.WriteLine(c.F());

        A direct = new B();
        Console.WriteLine(direct.F());
    }
}
