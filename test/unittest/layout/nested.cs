// `packed`, arrays, a nested union (with a name: a field; without one: its names are the names of the struct).
/* EXPECT

5 16
3 1073741824 7 7 9
8

*/

import System;

using System;
using System.Runtime.InteropServices;
using language csharp; using language layout;

packed struct Header { Byte kind; Int32 size; }

struct Packet
{
    Int32 kind;
    union { Int32 i; Single f; } value;
    union { Int16 lo; Int16 other; };
    Byte tag[4];
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Marshal.SizeOf<Header>() + " " + Marshal.SizeOf<Packet>());
        Packet p = new Packet();
        p.kind = 3; p.value.f = 2.0f; p.lo = 7;
        p.tag[1] = 9;
        Console.WriteLine(p.kind + " " + p.value.i + " " + p.lo + " " + p.other + " " + p.tag[1]);
        Console.WriteLine(Marshal.SizeOf<Header>() + 3);
    }
}
