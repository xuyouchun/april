// A class or a struct that has parameters has a primary constructor: the parameters are those of its constructor, and the members use them as fields (language records).

/* EXPECT

5
6 4
hello bob
10
3 4
7
plain 1
box 9
no field 3

*/

import System;

using System;
using language records; using language csharp;

class Counter(Int32 start)
{
    Int32 __value = start;

    public Int32 Next() { return ++__value; }
}

class Base
{
    public String Greeting;
    public Base(String greeting) { Greeting = greeting; }
}

class Person(String name, String greeting) : Base(greeting)
{
    public String Hello() { return Greeting + " " + name; }
}

struct Size(Int32 w, Int32 h)
{
    public Int32 Area() { return w * h; }
}

class Box<T>(T item) where T : IEquatable<T>
{
    public T Get() { return item; }
}

class Taken(Int32 count)
{
    // The member that has the name of the parameter is the one that the body uses.
    public Int32 count = 3;

    public Int32 Value() { return count; }
}

class Plain
{
    public Int32 X = 1;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var c = new Counter(4);
        Console.WriteLine(c.Next());
        Console.WriteLine(c.Next() + " " + 4);

        var p = new Person("bob", "hello");
        Console.WriteLine(p.Hello());

        Console.WriteLine(new Size(2, 5).Area());

        var s = new Size(3, 4);
        Console.WriteLine(s.Area() / 4 + " " + s.Area() / 3);

        var b = new Box<Int32>(7);
        Console.WriteLine(b.Get());

        Console.WriteLine("plain " + new Plain().X);
        Console.WriteLine("box " + new Box<Int32>(9).Get());
        Console.WriteLine("no field " + new Taken(8).Value());
    }
}
