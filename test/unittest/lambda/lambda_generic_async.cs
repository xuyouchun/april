// Generic methods that await (the state object is a generic class), and generic iterators, with lambdas that use the generic params, the
// variables of the method and the members of the object.

/* EXPECT

static 9 s
instance 112
after await 7
box 15/015 text/0text
twice 15 15
sum 12
iter 1 2 3 ok
done

*/

import System;

using System;
using System.Collections;
using System.Threading.Tasks;
using language async;
using language csharp;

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

class Box<U>
{
    U item;
    public Box(U item) { this.item = item; }

    // A method of a generic type that awaits, with a lambda.
    public Task<String> Show(Int32 extra)
    {
        // A variable of the type U and a param that live across the await, and a member.
        U copy = item;
        Delegate<String> f = () => copy + "/" + extra + item;
        await Task.Run(() => 1);
        return f();
    }

    // An iterator of a generic type: the lambda uses a variable of the type U.
    public IEnumerable<String> Twice()
    {
        U copy = item;
        Delegate<String> f = () => "" + copy;
        yield return f();
        yield return f();
    }
}

class Program
{
    Int32 bias = 100;

    // A generic method that awaits: the lambdas use T, a variable of T, a modified variable.
    static Task<T> Pass<T>(T v)
    {
        Delegate<T, T> f = x => x;
        T w = v;
        Delegate<T> g = () => w;
        await Task.Run(() => 1);
        return f(g());
    }

    // An instance method: the lambda uses a member and a variable.
    Task<Int32> Instance<T>(T v, Int32 d)
    {
        Int32 n = d;
        Delegate<Int32> read = () => n + bias;
        await Task.Run(() => 1);
        return read() + 7;
    }

    // The lambda is made before the await and called after it.
    static Task<Int32> After<T>(T v)
    {
        Int32 x = 6;
        Delegate<Int32> f = () => x + 1;
        await Task.Run(() => 1);
        return f();
    }

    // The constraint of the param.
    static Task<T> Sum<T>(T[] items) where T : IAddable<T>
    {
        Delegate<T, T, T> plus = (T a, T b) => a.Plus(b);
        T total = items[0];
        await Task.Run(() => 1);
        for (Int32 i = 1; i < items.Length; i++)
            total = plus(total, items[i]);
        return total;
    }

    // An iterator of a generic method, with lambdas that use T and a variable of T.
    static IEnumerable<T> Repeat<T>(T v, Int32 n)
    {
        T w = v;
        Delegate<T> g = () => w;
        Delegate<T, T> same = x => x;
        for (Int32 i = 0; i < n; i++)
            yield return same(g());
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("static " + Pass<Int32>(9).GetAwaiter().GetResult() + " " + Pass<String>("s").GetAwaiter().GetResult());
        Console.WriteLine("instance " + new Program().Instance<String>("a", 5).GetAwaiter().GetResult());
        Console.WriteLine("after await " + After<String>("q").GetAwaiter().GetResult());
        Console.WriteLine("box " + new Box<Int32>(15).Show(0).GetAwaiter().GetResult() + " "
                            + new Box<String>("text").Show(0).GetAwaiter().GetResult());

        String twice = "";
        foreach (String x in new Box<Int32>(15).Twice()) twice += x + " ";
        Console.WriteLine("twice " + twice.Trim());

        Meters[] lengths = new Meters[] { new Meters(3), new Meters(4), new Meters(5) };
        Console.WriteLine("sum " + Sum<Meters>(lengths).GetAwaiter().GetResult().Value);

        String text = "";
        foreach (Int32 x in Repeat<Int32>(1, 1)) text += x + " ";
        foreach (Int32 x in Repeat<Int32>(2, 1)) text += x + " ";
        foreach (Int32 x in Repeat<Int32>(3, 1)) text += x + " ";
        Console.WriteLine("iter " + text + "ok");

        Console.WriteLine("done");
    }
}
