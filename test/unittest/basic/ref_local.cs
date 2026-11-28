// A ref local variable is another name of a variable (ref Int32 r = ref x;), or keeps the address of an element of an array, a
// field, or the result of a method that returns ref T (ref Int32 r = ref a[i];): it is read, assigned and changed, a struct is
// used by its members, and it is made again each time the statement runs (a loop).

/* EXPECT

13 13
26
50 changed changed
10 21
0 126 213 300
7
*/

import System;
using System;

struct P { public Int32 X; public Int32 Y; public Void Inc() { X++; } }

class Holder
{
    public Int32 V = 11;
    public String S = "str";
    public P Pt;

    public ref Int32 GetV() => ref V;
}

class Program
{
    static ref Int32 At(Int32[] a, Int32 i) => ref a[i];

    [EntryPoint]
    public static void Main()
    {
        Int32[] arr = new Int32[4];
        ref Int32 r = ref arr[2];
        r = 9;
        r += 3;
        r++;
        Console.WriteLine(arr[2] + " " + r);

        ref Int32 q = ref At(arr, 1);
        q = r * 2;
        Console.WriteLine(arr[1]);

        Holder h = new Holder();
        ref Int32 v = ref h.V;
        v = 50;
        ref String s = ref h.S;
        s = "changed";
        Console.WriteLine(h.V + " " + h.S + " " + s);

        ref P p = ref h.Pt;
        p.X = 3;
        p.Inc();
        P z = new P();
        z.X = 10; z.Y = 20;
        p = z;
        p.Y += 1;
        Console.WriteLine(h.Pt.X + " " + h.Pt.Y);

        for (Int32 i = 0; i < 4; i++)
        {
            ref Int32 e = ref arr[i];
            e = e + 100 * i;
        }
        Console.WriteLine(arr[0] + " " + arr[1] + " " + arr[2] + " " + arr[3]);

        ref Int32 g = ref h.GetV();
        g = 7;
        Console.WriteLine(h.V);
    }
}
