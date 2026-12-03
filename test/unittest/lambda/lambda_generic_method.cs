// Lambdas in generic methods that use the generic params: the types of the params and of the variables, a variable that is captured, that is
// modified, the object of the method, a lambda in a lambda, the constraints, the static members of the class.

/* EXPECT

7 s
7 s
11 hello!
5 7
list 3 [a|b|c]
10 12 14
sum 15
nested 221 ba
this 1007 xx
static 41
pair 3:three 4:four
done

*/

import System;

using System;
using System.Collections;

interface IAddable<T>
{
    T Plus(T other);
}

struct Meters : IAddable<Meters>
{
    public Int32 Value;
    public Meters(Int32 value) { Value = value; }
    public Meters Plus(Meters other) { return new Meters(Value + other.Value); }
}

class Pair<A, B>
{
    public A First;
    public B Second;
    public Pair(A first, B second) { First = first; Second = second; }
}

class Box
{
    String item;
    public Box(String item) { this.item = item; }

    // The object of the method, a member of it, and a variable of the type of the method.
    public String Both<T>(T extra)
    {
        T copy = extra;
        Delegate<String> f = () => item + "" + copy;
        return f();
    }
}

class Program
{
    static Int32 offset = 40;
    static Int32 Hidden(Int32 x) { return x + offset; }

    // No variable: the types of the lambda are those of the method.
    static T Identity<T>(T v)
    {
        Delegate<T, T> f = x => x;
        return f(v);
    }

    static T Typed<T>(T v)
    {
        Delegate<T, T> f = (T x) => x;
        return f(v);
    }

    // A variable of the type T is captured.
    static T Captured<T>(T v)
    {
        T w = v;
        Delegate<T> f = () => w;
        return f();
    }

    // The variables are of T and of another type, and one is modified.
    static String Mixed<T>(T v, String suffix)
    {
        Int32 count = 0;
        T last = v;
        Delegate<Void, T> push = (T x) => { last = x; count += 1; };
        push(v);
        push(v);
        return last + suffix + (count == 2? "" : "?");
    }

    // The constraints of the param: the members of the constraint are used by the lambda.
    static T Total<T>(T[] items) where T : IAddable<T>
    {
        T total = items[0];
        Delegate<Void, T> add = (T x) => { total = total.Plus(x); };
        for (Int32 i = 1; i < items.Length; i++)
            add(items[i]);
        return total;
    }

    // A generic type that has the items, and a lambda that is given to a method of it.
    static String Join<T>(List<T> items)
    {
        String text = "";
        Delegate<Void, T> each = (T x) => { text += (text == ""? "" : "|") + x; };
        for (Int32 i = 0; i < items.Count; i++)
            each(items[i]);
        return "list " + items.Count + " [" + text + "]";
    }

    static Int32 Apply<T>(T v, Delegate<Int32, T> f) { return f(v); }

    static Int32 Passed<T>(T v, Int32 k)
    {
        return Apply(v, (T x) => k + 1);
    }

    // A lambda in a lambda.
    static String Nested<T>(T first, T second)
    {
        String log = "";
        Delegate<Delegate<T, T>, T> outer = (T a) =>
        {
            Delegate<T, T> inner = (T b) => { log += b; return a; };
            return inner;
        };

        Delegate<T, T> g = outer(first);
        g(second);
        g(first);
        return log;
    }

    // The static members of the class, and a lambda that uses them.
    static Int32 Static<T>(T v)
    {
        Int32 k = 1;
        Delegate<Int32, T> f = (T x) => Hidden(k);
        return f(v);
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Identity<Int32>(7) + " " + Identity<String>("s"));
        Console.WriteLine(Typed<Int32>(7) + " " + Typed<String>("s"));
        Console.WriteLine(Captured<Int32>(11) + " " + Captured<String>("hello!"));
        Console.WriteLine(Passed<String>("a", 4) + " " + Passed<Int32>(1, 6));
        Console.WriteLine(Join<String>(new List<String> { "a", "b", "c" }));

        Console.WriteLine(Mixed<Int32>(10, "") + " " + Mixed<Int32>(12, "") + " " + Mixed<Int32>(14, ""));

        Meters[] lengths = new Meters[] { new Meters(1), new Meters(2), new Meters(3), new Meters(4), new Meters(5) };
        Console.WriteLine("sum " + Total<Meters>(lengths).Value);

        Console.WriteLine("nested " + Nested<Int32>(1, 2).Length + Nested<Int32>(1, 2) + " " + Nested<String>("a", "b"));

        Console.WriteLine("this " + new Box("100").Both<Int32>(7) + " " + new Box("x").Both<String>("x"));

        Console.WriteLine("static " + Static<Int32>(3));

        Pair<Int32, String> p = new Pair<Int32, String>(3, "three");
        Pair<Int32, String> q = new Pair<Int32, String>(4, "four");
        Delegate<String, Pair<Int32, String>> show = (Pair<Int32, String> x) => x.First + ":" + x.Second;
        Console.WriteLine("pair " + show(p) + " " + show(q));

        Console.WriteLine("done");
    }
}
