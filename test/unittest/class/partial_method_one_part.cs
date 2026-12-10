// A partial method: the declaration has no body, the implementation has it, they can be in one part of the type; without an implementation the calls do nothing.

/* EXPECT

changing 4
done 4
silent

*/

import System;

using System;
using language csharp;

partial class Model
{
    partial void OnChanging(Int32 v);

    partial void OnChanging(Int32 v)
    {
        Console.WriteLine("changing " + v);
    }

    partial void OnNothing(Int32 v);

    public void Set(Int32 v)
    {
        OnChanging(v);
        OnNothing(v);
        Console.WriteLine("done " + v);
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        new Model().Set(4);
        Console.WriteLine("silent");
    }
}
