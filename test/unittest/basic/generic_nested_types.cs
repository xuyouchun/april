// A class or a struct that is nested in a generic class: Cell is Bag<T>.Cell inside of Bag<T>, as it is written outside of it
// (Bag<Int32>.Node); the members of it that are of T are those of the arguments.

/* EXPECT

b 2 cell4
3 3
3 9

*/

import System;

using System;

class Bag<T>
{
    public class Node { public T Value; public Node Next; public Node(T v) { Value = v; } }
    public struct Cell { public T V; public Int32 W; }

    public Node Head;
    public Cell C;

    public Void Push(T v) { Node n = new Node(v); n.Next = Head; Head = n; }
    public T Top() { return Head.Value; }
    public Int32 Count() { Int32 c = 0; for (Node n = Head; n != null; n = n.Next) c++; return c; }
}

class Pair<T>
{
    public struct Cell { public T V; public Int32 W; }
    public Pair<T>.Cell C;
    public Cell Get() { return C; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Bag<String> b = new Bag<String>();
        b.Push("a"); b.Push("b");
        b.C.V = "cell"; b.C.W = 4;
        Console.WriteLine(b.Top() + " " + b.Count() + " " + b.C.V + b.C.W);

        Bag<Int32> i = new Bag<Int32>();
        i.Push(3);
        Bag<Int32>.Node n = i.Head;
        Console.WriteLine(n.Value + " " + i.Top());

        Pair<Int32> p = new Pair<Int32>();
        p.C.W = 3;
        p.C.V = 9;
        Console.WriteLine(p.Get().W + " " + p.C.V);
    }
}
