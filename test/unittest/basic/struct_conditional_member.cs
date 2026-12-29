// A member of the value of a condition expression ((c ? a : b).X, (c ? f() : g()).M()): the value is a struct that is held in a local variable, and the member is
// taken of its address (the native code had no place for the struct that the calls write, the interpreter read what was not there).

/* EXPECT

3 4
8 13
1 4
8 6
False True
2 18
21
5

*/

import System;

using System;
public struct R { public Int32 X; public R(Int32 x) { X = x; } public Int32 Twice() { return X * 2; } public Int32 Plus(Int32 k) { return X + k; } }
class P
{
    static R? A(Int32 i) { if (i > 0) return new R(i); return null; }
    static R B(Int32 i) { return new R(i); }
    R f1 = new R(7), f2 = new R(8);
    [EntryPoint]
    public static void Main()
    {
        Boolean t = true, f = false;
        R a = new R(1), b = new R(2);
        Console.WriteLine((t ? B(3) : B(4)).X + " " + (f ? B(3) : B(4)).X);
        Console.WriteLine((f ? B(3) : B(4)).Twice() + " " + (t ? B(3) : B(4)).Plus(10));
        Console.WriteLine((t ? a : b).X + " " + (f ? a : b).Twice());
        P p = new P();
        Console.WriteLine((f ? p.f1 : p.f2).X + " " + (t ? new R(5) : new R(6)).Plus(1));
        Console.WriteLine((f ? A(2) : null).HasValue + " " + (t ? A(2) : null).HasValue);
        Console.WriteLine((t ? A(2) : null).Value.X + " " + (f ? A(2) : A(9)).Value.Twice());
        Int32 s = (t ? B(1) : B(2)).X + (f ? B(10) : B(20)).X;
        Console.WriteLine(s);
        Int32 q = (t ? (f ? B(1) : B(5)) : B(2)).X;
        Console.WriteLine(q);
    }
}
