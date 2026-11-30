// A method (or a constructor) that has params is compared by the type of its items: F(D, params Object[]) is better than F(params Object[]) for (D, E),
// F(String, params Object[]) is better than F(Object, params Object[]) for a string, and a call that fits only the first one does not change.

/* EXPECT

A1
B1
B0
A2
S2
O2
C

*/

import System;

using System;

class D { }

class E { }

class Doc
{
    public Doc(params Object[] content) { Console.WriteLine("A" + content.Length); }

    public Doc(D d, params Object[] content) { Console.WriteLine("B" + content.Length); }

    public Doc(Doc other) { Console.WriteLine("C"); }
}

class Program
{
    static String F(String a, params Object[] rest) { return "S" + (rest.Length + 1); }

    static String F(Object a, params Object[] rest) { return "O" + (rest.Length + 1); }

    [EntryPoint]
    public static void Main()
    {
        Doc a = new Doc(new E());
        Doc b = new Doc(new D(), new E());
        Doc c = new Doc(new D());
        Doc d = new Doc(new E(), new E());
        Console.WriteLine(F("x", 1));
        Console.WriteLine(F(5, 1));
        Doc e = new Doc(a);
    }
}
