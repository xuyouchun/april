// A lambda that modifies a variable of an iterator or of a method that awaits (the variable is a field of the state object, the lambda has
// the state object): the method sees what the lambda does, the lambda sees what the method does, as in C#.

/* EXPECT

running 1 3 6 10
await 10
after 2 6
param 11
nested 3 6
generic 1 2
instance 111 122
type 10 71
async generic 4
async iterator 2 6 12
loop 0 1 2
fresh 0 10 20 1 2 11 21 12
fresh await 5 10 105 110
by two lambdas 3 5
done

*/

import System;

using System;
using System.Collections;
using System.Threading.Tasks;
using language async;
using language csharp;

class Box<U>
{
    U item;
    public Box(U item) { this.item = item; }

    // A variable of the type U, and one of Int32.
    public IEnumerable<String> Run(U other)
    {
        U last = item;
        Int32 count = 0;
        Delegate<Void, U> set = (U x) => { last = x; count += 1; };
        yield return "" + last + count;
        set(other);
        yield return "" + last + count;
    }
}

class Program
{
    Int32 bias = 100;

    // The lambda adds to a variable of the iterator, the iterator reads it.
    static IEnumerable<Int32> Running(Int32 n)
    {
        Int32 total = 0;
        Delegate<Void, Int32> add = (Int32 x) => { total += x; };
        for (Int32 i = 1; i <= n; i++)
        {
            add(i);
            yield return total;
        }
    }

    // A method that awaits.
    static Task<Int32> Await()
    {
        Int32 total = 0;
        Delegate<Void> add = () => { total += 5; };
        await Task.Run(() => 1);
        add();
        add();
        return total;
    }

    // The method changes the variable after the lambda is made, the lambda reads it.
    static IEnumerable<Int32> After()
    {
        Int32 x = 1;
        Delegate<Int32> f = () => x + 1;
        yield return f();
        x = 5;
        yield return f();
    }

    // The param of the method of the user.
    static IEnumerable<Int32> Param(Int32 start)
    {
        Delegate<Void> bump = () => { start += 10; };
        bump();
        yield return start;
    }

    // A lambda in a lambda.
    static IEnumerable<Int32> Nested()
    {
        Int32 total = 0;
        Delegate<Delegate<Void>> make = () => { Delegate<Void> inner = () => { total += 3; }; return inner; };
        Delegate<Void> g = make();
        g();
        yield return total;
        g();
        yield return total;
    }

    // A generic method.
    static IEnumerable<T> Generic<T>(T a, T b)
    {
        T last = a;
        Delegate<Void, T> set = (T x) => { last = x; };
        yield return last;
        set(b);
        yield return last;
    }

    // The object of the method, and a field of it that the lambda modifies.
    IEnumerable<Int32> Instance()
    {
        Int32 n = 0;
        Delegate<Void> bump = () => { n += 1; bias += 10; };
        bump();
        yield return n + bias;
        bump();
        yield return n + bias;
    }

    static Task<Int32> AsyncGeneric<T>(T v)
    {
        Int32 n = 0;
        T w = v;
        Delegate<Void, T> set = (T a) => { w = a; n += 2; };
        await Task.Run(() => 1);
        set(v);
        set(v);
        return n;
    }

    // An async iterator.
    static IAsyncEnumerable<Int32> Steps()
    {
        Int32 total = 0;
        Delegate<Void, Int32> add = (Int32 x) => { total += x; };
        for (Int32 i = 1; i <= 3; i++)
        {
            await Task.Run(() => 1);
            add(i);
            add(i);
            yield return total;
        }
    }

    // Two lambdas that modify the same variable.
    static IEnumerable<Int32> Two()
    {
        Int32 v = 0;
        Delegate<Void> inc = () => { v += 1; };
        Delegate<Void> twice = () => { v += 2; };
        inc();
        twice();
        yield return v;
        twice();
        yield return v;
    }

    // The variable of a for loop that the method changes (i++) and a lambda reads.
    static IEnumerable<Int32> Loop(Int32 count)
    {
        for (Int32 i = 0; i < count; i++)
        {
            Delegate<Int32> f = () => i;
            yield return f();
        }
    }

    // A variable that is declared in a loop is a new one each time (as in a method that is not a state machine), across the yields.
    static IEnumerable<Int32> Fresh()
    {
        Delegate<Int32>[] steps = new Delegate<Int32>[3];

        for (Int32 i = 0; i < 3; i++)
        {
            Int32 n = i * 10;
            steps[i] = () => { n += 1; return n; };
            yield return n;
        }

        Delegate<Int32> first = steps[0];
        Delegate<Int32> second = steps[1];
        Delegate<Int32> third = steps[2];
        yield return first();
        yield return first();
        yield return second();
        yield return third();
        yield return second();
    }

    // The same in a method that awaits.
    static Task<String> FreshAwait()
    {
        Delegate<Int32>[] steps = new Delegate<Int32>[2];

        for (Int32 i = 0; i < 2; i++)
        {
            Int32 n = i * 100;
            steps[i] = () => { n += 5; return n; };
            await Task.Run(() => 1);
        }

        Delegate<Int32> first = steps[0];
        Delegate<Int32> second = steps[1];
        return first() + " " + first() + " " + second() + " " + second();
    }

    static Task<String> Steps2()
    {
        String text = "";
        await foreach (Int32 x in Steps()) text += x + " ";
        return text.Trim();
    }

    [EntryPoint]
    public static void Main()
    {
        String text = "running";
        foreach (Int32 x in Running(4)) text += " " + x;
        Console.WriteLine(text);

        Console.WriteLine("await " + Await().GetAwaiter().GetResult());

        text = "after";
        foreach (Int32 x in After()) text += " " + x;
        Console.WriteLine(text);

        foreach (Int32 x in Param(1)) Console.WriteLine("param " + x);

        text = "nested";
        foreach (Int32 x in Nested()) text += " " + x;
        Console.WriteLine(text);

        text = "generic";
        foreach (Int32 x in Generic<Int32>(1, 2)) text += " " + x;
        Console.WriteLine(text);

        text = "instance";
        foreach (Int32 x in new Program().Instance()) text += " " + x;
        Console.WriteLine(text);

        text = "type";
        foreach (String s in new Box<Int32>(1).Run(7)) text += " " + s;
        Console.WriteLine(text);

        Console.WriteLine("async generic " + AsyncGeneric<String>("q").GetAwaiter().GetResult());
        Console.WriteLine("async iterator " + Steps2().GetAwaiter().GetResult());

        text = "loop";
        foreach (Int32 x in Loop(3)) text += " " + x;
        Console.WriteLine(text);

        text = "fresh";
        foreach (Int32 x in Fresh()) text += " " + x;
        Console.WriteLine(text);

        Console.WriteLine("fresh await " + FreshAwait().GetAwaiter().GetResult());

        text = "by two lambdas";
        foreach (Int32 x in Two()) text += " " + x;
        Console.WriteLine(text);

        Console.WriteLine("done");
    }
}
