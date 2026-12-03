// A lambda that uses local variables and the members of the object (fields, properties, methods, this, base): the environment has the
// object of the method that made the lambda, and the members are reached through it.

/* EXPECT

108
4 104
223
104
6
clear 3

*/

import System;

using System;

class Base
{
    public Int32 Seed = 7;
    public Int32 Mix(Int32 v) { return v + Seed; }
}

class Program : Base
{
    Int32 bias = 100;
    Int32 Prop { get { return bias * 2; } }
    Int32 Add(Int32 a, Int32 b) { return a + b; }

    // A field and a local variable.
    Int32 Instance(Int32 x)
    {
        Int32 k = 3;
        Delegate<Int32, Int32> g = (Int32 a) => a + bias + k;
        return g(x);
    }

    // A local variable that is modified, and a field that is modified.
    void Bump(Int32 x)
    {
        Int32 total = 0;
        Delegate<Void, Int32> add = (Int32 a) => { total += a; bias += a; };
        add(x);
        add(x);
        Console.WriteLine(total + " " + bias);
    }

    // A property, a method, this and base.
    Int32 Mixed(Int32 x)
    {
        Int32 k = 1;
        Delegate<Int32, Int32> g = (Int32 a) => this.Add(a, Prop) + Mix(a) + base.Mix(k);
        return g(x);
    }

    // A lambda in a lambda.
    Int32 Nested(Int32 x)
    {
        Int32 k = 2;
        Delegate<Int32, Int32> f = (Int32 a) =>
        {
            Delegate<Int32, Int32> h = (Int32 b) => b + bias + k + a;
            return h(a);
        };
        return f(x);
    }

    // The lambda calls a lambda of the object, and a method of the object that takes it.
    Int32 Apply(Delegate<Int32, Int32> f, Int32 v) { return f(v); }

    Int32 Argument(Int32 x)
    {
        Int32 k = x;
        return Apply((Int32 v) => v * k + bias, 3);
    }

    void Clear()
    {
        Int32 n = 3;
        Delegate<Void> reset = () => { bias = 0; };
        reset();
        Console.WriteLine("clear " + (bias + n));
    }

    [EntryPoint]
    public static void Main()
    {
        Program p = new Program();
        Console.WriteLine(p.Instance(5));
        p.Bump(2);

        Program q = new Program();
        Console.WriteLine(q.Mixed(4));
        Console.WriteLine(q.Nested(1));

        Program r = new Program();
        Console.WriteLine(r.Argument(2) - 300 + 200);
        r.Clear();
    }
}
