// A call that returns a generic param and is a statement (q.Dequeue();) in a generic method: its value is dropped (it was left on the stack of the
// interpreter, and a caller that had a value on it, "" + F<Int32>(2), was broken). A generic type that has an array of the param, IEnumerable<T[]>,
// is a type that has generic params: its method gives the types of the arguments (Pieces<Int32>(a).ToArray() is Int32[][]).

/* EXPECT

1 1 1
1 3
chunks 2 2 1

*/

import System;

using System;
using System.Collections;
using System.Linq;

static class X
{
    public static Int32 Drop<K>(K x)
    {
        Queue<K> q = new Queue<K>();
        q.Enqueue(x);
        q.Dequeue();
        return 1;
    }

    public static IEnumerable<T[]> Pieces<T>(this IEnumerable<T> source)
    {
        T[] one = new T[1];
        yield return one;
        yield return new T[2];
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String a = "" + X.Drop<Int32>(2) + " " + X.Drop<String>("s") + " " + X.Drop<Int64>(5);
        Console.WriteLine(a);

        Int32[] items = new Int32[] { 1, 2, 3 };
        Int32[][] pieces = items.Pieces().ToArray();
        Console.WriteLine(pieces[0].Length + " " + (pieces[1].Length + 1));

        Int32[][] chunks = items.Chunk(2).ToArray();
        Console.WriteLine("chunks " + chunks.Length + " " + chunks[0].Length + " " + chunks[1].Length);
    }
}
