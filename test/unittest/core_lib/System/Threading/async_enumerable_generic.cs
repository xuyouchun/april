// Generic async iterators (IAsyncEnumerable<T> of a generic method): the state object is a generic class that calls the method that does the work.

/* EXPECT

repeat 7 7 7
instance 100 101 102
strings a-1 a-2
sum 12
lambda 4 4
box 5 5
done

*/

import System;

using System;
using System.Collections;
using System.Threading;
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

    // An async iterator of a generic type.
    public IAsyncEnumerable<U> Twice()
    {
        await Task.Run(() => 1);
        yield return item;
        yield return item;
    }
}

class Program
{
    Int32 start = 100;

    static Task<T> Later<T>(T value)
    {
        Delegate<T> work = () => { Thread.Sleep(5); return value; };
        return Task.Run(work);
    }

    // A static generic async iterator that waits for each item.
    static IAsyncEnumerable<T> Repeat<T>(T value, Int32 count)
    {
        for (Int32 i = 0; i < count; i++)
        {
            T v = await Later(value);
            yield return v;
        }
    }

    // An instance method: the state object has the object.
    IAsyncEnumerable<Int32> Counter<T>(T tag, Int32 count)
    {
        for (Int32 i = 0; i < count; i++)
        {
            await Task.Run(() => 1);
            yield return start + i;
        }
    }

    // Two params of the method.
    static IAsyncEnumerable<String> Labels<T, K>(T prefix, K start, Int32 count)
    {
        for (Int32 i = 1; i <= count; i++)
        {
            await Task.Run(() => 1);
            yield return prefix + "-" + i;
        }
    }

    // The constraint of the param, and a lambda that uses it.
    static IAsyncEnumerable<T> Totals<T>(T[] items) where T : IAddable<T>
    {
        Delegate<T, T, T> plus = (T a, T b) => a.Plus(b);
        T total = items[0];
        for (Int32 i = 1; i < items.Length; i++)
        {
            await Task.Run(() => 1);
            total = plus(total, items[i]);
            yield return total;
        }
    }

    static IAsyncEnumerable<T> Same<T>(T v, Int32 n)
    {
        Delegate<T, T> keep = x => x;
        T w = v;
        Delegate<T> read = () => w;
        for (Int32 i = 0; i < n; i++)
        {
            await Task.Run(() => 1);
            yield return keep(read());
        }
    }

    static Task<String> Run()
    {
        String text = "";

        await foreach (Int32 x in Repeat<Int32>(7, 3)) text += x + " ";
        text += "|";
        await foreach (Int32 x in new Program().Counter<String>("t", 3)) text += x + " ";
        text += "|";
        await foreach (String s in Labels<String, Int32>("a", 0, 2)) text += s + " ";
        text += "|";

        Int32 last = 0;
        await foreach (Meters m in Totals<Meters>(new Meters[] { new Meters(3), new Meters(4), new Meters(5) })) last = m.Value;
        text += last + "|";

        await foreach (Int32 x in Same<Int32>(4, 2)) text += x + " ";
        text += "|";
        await foreach (Int32 x in new Box<Int32>(5).Twice()) text += x + " ";

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        String[] parts = Run().GetAwaiter().GetResult().Split('|');

        Console.WriteLine("repeat " + parts[0].Trim());
        Console.WriteLine("instance " + parts[1].Trim());
        Console.WriteLine("strings " + parts[2].Trim());
        Console.WriteLine("sum " + parts[3].Trim());
        Console.WriteLine("lambda " + parts[4].Trim());
        Console.WriteLine("box " + parts[5].Trim());
        Console.WriteLine("done");
    }
}
