/* EXPECT_ERROR (unmanaged) */

import System;

using System;
using System.Runtime;

struct Named
{
    public Int32 Id;
    public String Name;
}

struct Pair<T>
{
    public T First;
    public T Second;
}

class Item
{
    public Int32 Id;
}

interface IItem
{
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(NativeMemory.SizeOf<Pair<String>>());
    }
}
