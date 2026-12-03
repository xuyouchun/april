import System;
using System;
/* EXPECT_ERROR the generic type "Box" is nested more than 32 levels deep */
// The member Wrap<K> gives Box<Pair<K, T>>, a type that has the same member: Box<Pair<K2, Pair<K, T>>>, ... without end.
// The compiler used to run out of memory (and the computer with it): it stops now.
class Pair<A, B>
{
    public A First;
    public B Second;
}

class Box<T>
{
    public Box<Pair<K, T>> Wrap<K>()
    {
        return new Box<Pair<K, T>>();
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Box<Int32> b = new Box<Int32>();
    }
}
