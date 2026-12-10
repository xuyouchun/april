// The type Delegate<..> can have the names and the default values of its params (like the items of a tuple type): the first argument is the
// return type (its name is not used), the others are the params. The names are not part of the type; a call can use them and the defaults.

/* EXPECT

4
5
43
8
111
103
6
16
21
x4
y5
2
12
99

*/

import System;

using System;

typedef Sub = Delegate<Int32 result, Int32 a, Int32 b>;
typedef Add = Delegate<Int32 result, Int32 a, Int32 b = 10, Int32 c = 100>;

class Holder
{
    public Delegate<Int32 result, Int32 x, Int32 y> F;
}

class Program
{
    static Int32 Apply(Delegate<Int32 result, Int32 left, Int32 right = 2> op, Int32 value)
    {
        return op(value);
    }

    [EntryPoint]
    public static void Main()
    {
        Sub f = (Int32 a, Int32 b) => a - b;
        Console.WriteLine(f(b: 1, a: 5));
        Console.WriteLine(f(7, b: 2));

        Delegate<Int32, Int32 p, Int32 q> g = (Int32 a, Int32 b) => a * 10 + b;
        Console.WriteLine(g(q: 3, p: 4));

        // A field.
        Holder h = new Holder();
        h.F = (Int32 a, Int32 b) => a - b;
        Console.WriteLine(h.F(y: 1, x: 9));

        // Default values: the params after the last argument take them, a named argument can skip some.
        Add add = (Int32 a, Int32 b, Int32 c) => a + b + c;
        Console.WriteLine(add(1));
        Console.WriteLine(add(1, 2));
        Console.WriteLine(add(1, 2, 3));
        Console.WriteLine(add(1, c: 5));

        // The names and the defaults can be written at the use of Func and Action (the typedefs of Delegate).
        Func<Int32 result, Int32 a, Int32 b = 7> mul = (Int32 a, Int32 b) => a * b;
        Console.WriteLine(mul(3));

        Action<Int32 a, String s = "x"> act = (Int32 a, String s) => { Console.WriteLine(s + a); };
        act(4);
        act(s: "y", a: 5);

        // A param of a method.
        Console.WriteLine(Apply((Int32 l, Int32 r) => l - r, 4));
        Console.WriteLine(Apply((Int32 l, Int32 r) => l * r, 6));

        // The names and the default values are not part of the type: the same delegate is the type with other names, or with none.
        Func<Int32, Int32, Int32> plain = (Int32 a, Int32 b) => a + b;
        Sub renamed = plain;
        Console.WriteLine(renamed(b: 90, a: 9));
    }
}
