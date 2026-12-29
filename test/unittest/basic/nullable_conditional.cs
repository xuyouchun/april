// The condition expression with a nullable: `c ? x : null` has the type T? when x is a value (a number or a struct), and the nullable that is one of the
// branches when the other is its value or the null. The branches are written at the place of the result as a nullable (the native code had a stack
// that was not the same at the end of the two branches).

/* EXPECT

num True False 5
arg 3 -1
ret 5 -1 7 9
struct True False
nested True True False
nested-null True False False
field False 3
coalesce 3 9

*/

import System;

using System;

public struct R
{
    public Int32 X;
    public R(Int32 x) { X = x; }
}

class Program
{
    static R? A(Int32 i) { if (i > 0) return new R(i); return null; }
    static Int32 Take(Int32? v) { return v == null ? -1 : v.Value; }
    static Int32? G(Boolean c) { return c ? 5 : null; }
    static Int32? H(Boolean c, Int32? v) { return c ? v : 7; }
    static R? F4(Int32 k, Int32 i) { R? part = k == 1 ? A(i) : (k == 2 ? A(i + 1) : A(0)); return part; }
    static R? F5(Int32 k, Int32 i) { R? part = k == 1 ? A(i) : (k == 2 ? null : A(0)); return part; }

    R? field;

    [EntryPoint]
    public static void Main()
    {
        Boolean t = true, f = false;
        Int32? a = t ? 5 : null, b = f ? 5 : null;
        Console.WriteLine("num " + (a != null) + " " + (b != null) + " " + a.Value);
        Console.WriteLine("arg " + Take(t ? 3 : null) + " " + Take(f ? 3 : null));
        Console.WriteLine("ret " + Take(G(t)) + " " + Take(G(f)) + " " + Take(H(f, null)) + " " + Take(H(t, 9)));
        Console.WriteLine("struct " + ((t ? A(2) : null) != null) + " " + ((f ? A(2) : null) != null));
        Console.WriteLine("nested " + (F4(1, 5) != null) + " " + (F4(2, 5) != null) + " " + (F4(3, 5) != null));
        Console.WriteLine("nested-null " + (F5(1, 5) != null) + " " + (F5(2, 5) != null) + " " + (F5(3, 5) != null));
        Program p = new Program();
        p.field = f ? A(3) : null;
        R? z = t ? A(3) : (f ? A(1) : null);
        Console.WriteLine("field " + (p.field != null) + " " + z.Value.X);
        R? q = (t ? A(3) : null) ?? new R(9);
        R? w = (f ? A(3) : null) ?? new R(9);
        Console.WriteLine("coalesce " + q.Value.X + " " + w.Value.X);
    }
}
