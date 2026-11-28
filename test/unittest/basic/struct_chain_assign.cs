// The value of the assignment of a struct is the struct that was assigned: p = q = v gives both of them the value (the
// destination of the inner assignment is kept and copied to the one of the outer), in the variables, the params, the fields,
// the elements of arrays, the properties, and where the value is used as an argument or is returned. The structs are copies:
// a change of one does not change the other.

/* EXPECT

locals 3 3 3
params 5 5
fields 7 7 7
static 9 9
array 0 1 1 1
two arrays 2 2
property 4 4
nested 6 6 6 6
from call 8 8
argument 10 10
return 12 12
copies 1 99 3
new 15 15
inner 20 20 21
double 2 2 2

*/

import System;

using System;

struct P
{
    public Double X;
    public Double Y;

    public P(Double x, Double y)
    {
        X = x;
        Y = y;
    }
}

class Holder
{
    public P First;
    public P Second;
    public P Third;

    private P __stored;

    public P Stored
    {
        get { return __stored; }
        set { __stored = value; }
    }

    public static P Shared;
    public static P Other;
}

class Program
{
    static P Make(Double x) => new P(x, x * 2);

    static Double Take(P p) => p.X;

    static P Both(P v, out P other)
    {
        P a;
        return a = other = v;
    }

    static Int32 __calls;

    static P Counted(Double x)
    {
        __calls++;
        return new P(x, 0);
    }

    static Double Locals()
    {
        P a, b, c;
        a = b = c = new P(3, 0);
        Console.WriteLine("locals " + a.X + " " + b.X + " " + c.X);
        return a.X;
    }

    static void Params(P first, P second)
    {
        first = second = new P(5, 0);
        Console.WriteLine("params " + first.X + " " + second.X);
    }

    [EntryPoint]
    public static void Main()
    {
        Locals();
        Params(new P(1, 1), new P(2, 2));

        Holder h = new Holder();
        h.First = h.Second = h.Third = new P(7, 0);
        Console.WriteLine("fields " + h.First.X + " " + h.Second.X + " " + h.Third.X);

        Holder.Shared = Holder.Other = new P(9, 0);
        Console.WriteLine("static " + Holder.Shared.X + " " + Holder.Other.X);

        P[] a = new P[4];
        a[1] = a[2] = a[3] = new P(1, 0);
        Console.WriteLine("array " + a[0].X + " " + a[1].X + " " + a[2].X + " " + a[3].X);

        P[] b = new P[2];
        P[] c = new P[2];
        b[0] = c[1] = new P(2, 0);
        Console.WriteLine("two arrays " + b[0].X + " " + c[1].X);

        Holder hp = new Holder();
        P local;
        hp.Stored = local = new P(4, 0);
        Console.WriteLine("property " + hp.Stored.X + " " + local.X);

        P n1, n2, n3, n4;
        n1 = n2 = n3 = n4 = new P(6, 0);
        Console.WriteLine("nested " + n1.X + " " + n2.X + " " + n3.X + " " + n4.X);

        P r1, r2;
        r1 = r2 = Make(8);
        Console.WriteLine("from call " + r1.X + " " + r2.X);

        P t1, t2;
        t2 = new P(10, 0);
        Console.WriteLine("argument " + Take(t1 = t2) + " " + t1.X);

        P other;
        P got = Both(new P(12, 0), out other);
        Console.WriteLine("return " + got.X + " " + other.X);

        // The structs are copies.
        P u, v, w;
        u = v = new P(1, 0);
        v.X = 99;
        w = u;
        w.X = 3;
        Console.WriteLine("copies " + u.X + " " + v.X + " " + w.X);

        // The right side is made once.
        __calls = 0;
        P x1, x2;
        x1 = x2 = Counted(15);
        Console.WriteLine("new " + x1.X + " " + x2.X + (__calls == 1 ? "" : " calls " + __calls));

        // A chain inside of an expression.
        P e1, e2, e3;
        e1 = new P(20, 0);
        e3 = new P(21, 0);
        e2 = e1;
        e1 = e2 = new P(20, 0);
        Console.WriteLine("inner " + e1.X + " " + e2.X + " " + e3.X);

        // The same variable on both sides.
        P d = new P(2, 0);
        P f, g;
        f = g = d;
        Console.WriteLine("double " + d.X + " " + f.X + " " + g.X);
    }
}
