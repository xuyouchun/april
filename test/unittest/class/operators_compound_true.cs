// The operator += of a type is an instance method that changes the value (public void operator +=(Y y)); without it x += y is x = x + y. The operators true and false
// make a type a condition: if (x), while (x), for (;x;), do ... while (x).

/* EXPECT

acc 6 3
vec 4 6
fallback 5
struct 7
if on
while 3
for 2
do 1
off

*/

import System;

using System;
using language csharp;

class Acc
{
    public Int32 Sum;
    public Int32 Count;

    public void operator +=(Int32 v) { Sum += v; Count++; }
}

struct Vec
{
    public Int32 X;
    public Int32 Y;

    public Vec(Int32 x, Int32 y) { X = x; Y = y; }

    public void operator +=(Vec other) { X += other.X; Y += other.Y; }
    public static Vec operator +(Vec a, Vec b) { return new Vec(a.X + b.X, a.Y + b.Y); }
}

struct Num
{
    public Int32 V;
    public Num(Int32 v) { V = v; }
    public static Num operator +(Num a, Num b) { return new Num(a.V + b.V); }
}

struct Counter
{
    public Int32 Value;
    public Counter(Int32 v) { Value = v; }

    public void operator +=(Int32 n) { Value += n; }
}

class Flag
{
    public Int32 Level;
    public Flag(Int32 level) { Level = level; }

    public static Boolean operator true(Flag f) { return f.Level > 0; }
    public static Boolean operator false(Flag f) { return f.Level <= 0; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var acc = new Acc();
        acc += 1;
        acc += 2;
        acc += 3;
        Console.WriteLine("acc " + acc.Sum + " " + acc.Count);

        var v = new Vec(1, 2);
        v += new Vec(3, 4);
        Console.WriteLine("vec " + v.X + " " + v.Y);

        var n = new Num(2);
        n += new Num(3);
        Console.WriteLine("fallback " + n.V);

        var c = new Counter(2);
        c += 5;
        Console.WriteLine("struct " + c.Value);

        var on = new Flag(1);
        var off = new Flag(0);

        if (on)
            Console.WriteLine("if on");

        var k = new Flag(3);
        Int32 loops = 0;
        while (k)
        {
            loops++;
            k.Level--;
        }
        Console.WriteLine("while " + loops);

        var m = new Flag(2);
        Int32 steps = 0;
        for (; m; m.Level--)
            steps++;
        Console.WriteLine("for " + steps);

        var d = new Flag(1);
        Int32 once = 0;
        do { once++; d.Level--; } while (d);
        Console.WriteLine("do " + once);

        if (off)
            Console.WriteLine("on");
        else
            Console.WriteLine("off");
    }
}
