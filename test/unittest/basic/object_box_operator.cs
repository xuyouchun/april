// The result of an operator (String ==, !=, +, a user operator) that is taken as an Object is boxed: Object o = s == "true"; Show(s == t);

/* EXPECT

True
True
True
truex
False
True

*/

using System;
class P {
    [EntryPoint] public static void Main() {
        String s = "true"; String t = "x";
        Object o = s == "true"; Console.WriteLine(o);
        Object p = s != t; Console.WriteLine(p);
        Object q; q = s == "true"; Console.WriteLine(q);
        Object r = s + t; Console.WriteLine(r);
        Console.WriteLine((Object)(s == t));
        Show(s == "true");
    }
    static void Show(Object x) { Console.WriteLine(x); }
}
