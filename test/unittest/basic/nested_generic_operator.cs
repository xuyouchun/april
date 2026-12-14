// A generic class that is nested in a type: its operators take its own type (the instance of Box<T> is the same one wherever the name is read), and a private
// nested class uses its own name in its body.

/* EXPECT

True
4
True

*/

import System;

using System;

class Program
{
    public class Box<T>
    {
        public T V;
        public static Boolean operator ==(Box<T> a, Box<T> b) { return true; }
        public static Boolean operator !=(Box<T> a, Box<T> b) { return !(a == b); }
        public static Boolean Same(Box<T> a, Box<T> b) { return a == b; }
    }

    class Inner
    {
        public Int32 V;
        public static Inner Make() { Inner i = new Inner(); i.V = 4; return i; }
        public Boolean Same(Inner other) { return other.V == V; }
    }

    [EntryPoint]
    public static void Main()
    {
        Box<Int32> x = new Box<Int32>();
        Console.WriteLine(Box<Int32>.Same(x, x));
        Console.WriteLine(Inner.Make().V);
        Console.WriteLine(Inner.Make().Same(Inner.Make()));
    }
}
