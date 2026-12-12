// NativeMemory.SizeOf<T>() (sizeof(T) of the language c) is for the unmanaged types: the numbers, pointers, enums, the structs that have only them,
// and the generic structs that have only them (what the arguments are). A class, an interface, an array, a string, a struct that has a reference
// (also a generic one: Pair<String>) is an error (see errors/sizeof_*.cs).

/* EXPECT

plain 16 8 2 16 8 1
generic 8 16 4
param 8 16 4 1

*/

import System;

using System;
using System.Runtime;

struct Plain
{
    public Int32 A;
    public Int64 B;
}

struct Pair<T>
{
    public T First;
    public T Second;
}

enum Color : Int8 { Red, Green }

class Program
{
    static Int64 Bytes<T>() where T : unmanaged => NativeMemory.SizeOf<T>();

    static Int64 BytesOfPair<T>() where T : unmanaged => NativeMemory.SizeOf<Pair<T>>();

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("plain " + NativeMemory.SizeOf<Plain>() + " " + NativeMemory.SizeOf<Pair<Int32>>() + " " + NativeMemory.SizeOf<Pair<Int8>>()
            + " " + NativeMemory.SizeOf<Pair<Pair<Int32>>>() + " " + NativeMemory.SizeOf<Pair<Int32>>() + " " + NativeMemory.SizeOf<Color>());
        Console.WriteLine("generic " + NativeMemory.SizeOf<Pair<Int32>>() + " " + NativeMemory.SizeOf<Pair<Pair<Int32>>>() + " " + NativeMemory.SizeOf<Pair<Int16>>());
        Console.WriteLine("param " + BytesOfPair<Int32>() + " " + BytesOfPair<Pair<Int32>>() + " " + Bytes<Pair<Int16>>() + " " + Bytes<Color>());
    }
}
