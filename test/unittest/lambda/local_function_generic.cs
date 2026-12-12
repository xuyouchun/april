// Local functions that have type params: T Id<T>(T x) => x; . They cannot use the variables of their method, so each one is a static generic method of the type
// (the compiler makes it, with a name of its own): the calls infer the type args, or have them written. A function can be called before its declaration, can be
// in a block, a lambda, an iterator, a generic type; it can call itself and the functions of the blocks that have it.

/* EXPECT

7
inner1
other2
1
42
9
2
55
a 3 120
*/

import System; using language csharp;
using System;
using System.Collections;
class Box<T>
{
    public T Value;
    public List<T> Pair(T other)
    {
        // uses the T of the class
        List<T> Make<U>(T a, U tag, T b)
        {
            List<T> l = new List<T>();
            l.Add(a);
            l.Add(b);
            return l;
        }
        return Make(Value, "t", other);
    }
}
class Program
{
    static T Max<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) >= 0 ? a : b;

    static IEnumerable<T> Twice<T>(T item)
    {
        IEnumerable<U> Rep<U>(U x) { yield return x; yield return x; }
        foreach (T t in Rep(item))
            yield return t;
    }

    [EntryPoint]
    public static void Main()
    {
        // before its declaration
        Console.WriteLine(First(7));
        T First<T>(T x) => x;

        {
            String Name<T>(T x) => "inner" + x;
            Console.WriteLine(Name(1));
        }
        {
            String Name<T>(T x) => "other" + x;
            Console.WriteLine(Name(2));
        }

        // a function in a function, and a call of a function of the block
        T Id<T>(T x) => x;
        List<T> Wrap<T>(T x)
        {
            U Pass<U>(Int32 v, U u) => u;
            List<T> l = new List<T>();
            Pass(1, 0); l.Add(Id(x));
            return l;
        }
        Console.WriteLine(Wrap("w").Count);

        // in a lambda
        Func<Int32, Int32> f = n => { Int32 Dbl<T>(T t, Int32 k) => k * 2; return Dbl("x", n); };
        Console.WriteLine(f(21));

        // constraints, static, as a delegate
        static T Biggest<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) >= 0 ? a : b;
        Console.WriteLine(Biggest(3, 9));

        Box<String> box = new Box<String>();
        box.Value = "a";
        Console.WriteLine(box.Pair("b").Count);
        foreach (Int32 i in Twice(5))
            Console.Write(i);
        Console.WriteLine();
        Console.WriteLine(Id<String>("a") + " " + Count(
            Id(1), 3) + " " + Fact(5, "t"));
        Int32 Count<T>(T item, Int32 n)
        {
            List<T> list = new List<T>();
            for (Int32 i = 0; i < n; i++)
                list.Add(item);
            return list.Count;
        }
        Int32 Fact<T>(Int32 n, T tag) => n <= 1 ? 1 : n * Fact(n - 1, tag);
    }
}
