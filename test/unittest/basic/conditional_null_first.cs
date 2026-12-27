// `c == null ? null : value` has the type of the value (a struct): R? is the value, not an empty one.

/* EXPECT

True True True True
3
3

*/

using System;
struct R { public Int32 x, y; }
class C { public R B; }
class P {
    static R? F1(C c) { return c == null ? null : c.B; }
    static R? F2(C c) { R? r = c == null ? null : c.B; return r; }
    static R? F3(C c) { return c != null ? c.B : null; }
    static R? F4(C c) { if (c == null) return null; return c.B; }
    [EntryPoint] public static void Main() {
        C c = new C(); c.B.x = 3;
        Console.WriteLine(F1(c).HasValue + " " + F2(c).HasValue + " " + F3(c).HasValue + " " + F4(c).HasValue);
        R? q = F1(c); if (q.HasValue) Console.WriteLine(q.Value.x);
        R? w = F2(c); if (w.HasValue) Console.WriteLine(w.Value.x);
    }
}
