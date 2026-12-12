// The size of an inline array is the size of its items (no more: UInt8 A[5] and an Int32 are 12 bytes (a multiple of the alignment 4), not 16), and its type has a name
// that says it: Int32[4]. A Type is printed (Console.WriteLine, +, interpolation) by its full name.

/* EXPECT

4 3 12 8 16
Int32[4]
Int32[4] UInt8[2]
UInt8[16] String[2]
Double[3] Int32[2]
True
H
Int32
Collections.List<Int32>
type: H!
         H|H

*/

import System; using language literals;

using System;
using System.Utilities;
using System.Collections;
using System.Reflection;
using System.Runtime;

struct A4 { public UInt8 A[4]; }
struct A3 { public UInt8 A[3]; }
struct Mix { public UInt8 A[5]; public Int32 N; }
struct I2 { public Int32 A[2]; }
struct F4 { public Single A[4]; }

struct H { public Int32 Id; public UInt8 Tag[16]; public String Names[2]; }

class Bag<T> { public T Slots[3]; public Int32 Count[2]; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(NativeMemory.SizeOf<A4>() + " " + NativeMemory.SizeOf<A3>() + " " + NativeMemory.SizeOf<Mix>() + " " + NativeMemory.SizeOf<I2>()
                          + " " + NativeMemory.SizeOf<F4>());

        Int32 arr[4];
        UInt8 raw[2];
        H h = new H();
        Bag<Double> bag = new Bag<Double>();
        Console.WriteLine(arr.GetType());
        Console.WriteLine(arr.GetType().Name + " " + raw.GetType().FullName);
        Console.WriteLine(h.Tag.GetType() + " " + h.Names.GetType());
        Console.WriteLine(bag.Slots.GetType() + " " + bag.Count.GetType());
        Console.WriteLine(arr.GetType() == arr.GetType());
        Console.WriteLine(h.GetType());

        Int32 a = 10;
        Console.WriteLine(a.GetType());
        Console.WriteLine(typeof(List<Int32>));
        Type t = h.GetType();
        Console.WriteLine("type: " + t + "!");
        Console.WriteLine($"{t,10}|{t}");
    }
}
