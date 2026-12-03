// Lambdas that use local variables in the methods of a generic type: the variables of the type of its param, the members of the object, a
// variable or a param that is modified, a generic method of a generic type, a lambda in a lambda, a type that has two params.

/* EXPECT

6
16
k
it/z
19
17
nested 1 2 it
param 8 13
pair 3:three!
after 6
static 46
done

*/

import System;

using System;

class Box<U>
{
    U item;
    Int32 bias = 10;

    public Box(U item) { this.item = item; }

    // Local variables of the types Int32 and U.
    public Int32 Plain(Int32 d) { Delegate<Int32, Int32> f = x => x + d; return f(1); }
    public Int32 WithMember(Int32 d) { Delegate<Int32, Int32> f = x => x + d + bias; return f(1); }
    public U WithItem(U other) { U keep = other; Delegate<U> f = () => keep; return f(); }
    public String Both(U other) { U keep = other; Delegate<String> f = () => item + "/" + keep; return f(); }

    // A variable and a field that are modified.
    public Int32 Modified(Int32 d)
    {
        Int32 n = d;
        Delegate<Void> f = () => { n += 1; bias += 1; };
        f();
        f();
        return n + bias;
    }

    // A generic method of a generic type.
    public Int32 Generic<T>(T v, Int32 d)
    {
        T w = v;
        Delegate<T> f = () => w;
        f();
        Delegate<Int32, Int32> g = x => x + d + bias;
        return g(1);
    }

    // A lambda in a lambda: the inner one uses a variable of each, and a member.
    public String Nested(Int32 a)
    {
        String log = "";
        Delegate<Delegate<Int32>, Int32> outer = (Int32 b) =>
        {
            Delegate<Int32> inner = () => { log += a + b; return a + b; };
            return inner;
        };

        outer(1)();
        return "nested " + a + " " + log + " " + item;
    }

    // A param that is modified.
    public String Param(Int32 d)
    {
        Delegate<Int32, Int32> add = (Int32 x) => { d += x; return d; };
        add(3);
        return "param " + d + " " + add(5);
    }

    // The method changes the variable after the lambda is made: the lambda sees the new value.
    public Int32 After()
    {
        Int32 x = 1;
        Func<Int32> f = () => x + 1;
        x = 5;
        return f();
    }

    // Static method of a generic type.
    public static Int32 Static(Int32 k, U value)
    {
        U kept = value;
        Delegate<Int32, Int32> f = x => x + k + (kept == null? 0 : 5);
        return f(1);
    }
}

class Pair<A, B>
{
    A first;
    B second;

    public Pair(A first, B second) { this.first = first; this.second = second; }

    public String Show(String suffix)
    {
        A a = first;
        B b = second;
        Delegate<String> f = () => a + ":" + b + suffix;
        return f();
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Box<String> b = new Box<String>("it");
        Console.WriteLine(b.Plain(5));
        Console.WriteLine(b.WithMember(5));
        Console.WriteLine(b.WithItem("k"));
        Console.WriteLine(b.Both("z"));
        Console.WriteLine(b.Modified(5));
        Console.WriteLine(b.Generic<Int32>(3, 4));

        Console.WriteLine(new Box<String>("it").Nested(1));
        Console.WriteLine(new Box<Int32>(1).Param(5));

        Pair<Int32, String> p = new Pair<Int32, String>(3, "three");
        Console.WriteLine("pair " + p.Show("!"));

        Console.WriteLine("after " + b.After());
        Console.WriteLine("static " + Box<String>.Static(40, "x"));
        Console.WriteLine("done");
    }
}
