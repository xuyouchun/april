// A method that returns ref T gives the address of a variable (return ref x; => ref x;): the call is a variable. It is read,
// assigned, changed (+=, ++), passed as a ref (ref M()), and its members are used (M().X = 1, M().Inc()). A property or an
// indexer whose getter returns ref T is the same (b[i] = 1, b.P *= 2). The variable is a field, an element of an array, a ref
// param, a static field; a local variable cannot be returned (AP) .

/* EXPECT

7 7
b
42 43
11 str 3
5 6
9 9
42 0
5
15 2
7
200 new
1 5
15 2
100
40
18 18
33
n0
8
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
    public ref String GetS() { return ref S; }
    public ref P GetP() => ref Pt;
}

class ReadUses
{
    static ref T Larger<T>(ref T a, ref T b) where T : IComparable<T>
    {
        if (a.CompareTo(b) > 0)
            return ref a;

        return ref b;
    }

    static ref Int32 At(Int32[] a, Int32 i) => ref a[i];

    static ref P First(P[] a) => ref a[0];

    static Int32 __sum;
    static ref Int32 Sum() => ref __sum;

    public static void Run()
    {
        Int32 x = 3, y = 7;
        Console.WriteLine(Larger(ref x, ref y) + " " + Larger(ref y, ref x));

        String s = "a", t = "b";
        String big = Larger(ref s, ref t);
        Console.WriteLine(big);

        Int32[] arr = new Int32[3];
        arr[1] = 42;
        Int32 v = At(arr, 1);
        Console.WriteLine(v + " " + (At(arr, 1) + 1));
        At(arr, 2);

        Holder h = new Holder();
        Console.WriteLine(h.GetV() + " " + h.GetS() + " " + h.GetS().Length);

        P[] ps = new P[2];
        ps[0].X = 5; ps[0].Y = 6;
        P first = First(ps);
        Console.WriteLine(first.X + " " + First(ps).Y);

        h.Pt.X = 9;
        P q = h.GetP();
        Console.WriteLine(q.X + " " + h.GetP().X);

        Double d = At(arr, 1);
        Int64 l = Sum();
        Console.WriteLine(d + " " + l);
    }
}



class Holder2
{
    public Int32 V = 11;
    public String S = "str";
    public P Pt;

    public ref Int32 GetV() => ref V;
    public ref String GetS() => ref S;
    public ref P GetP() => ref Pt;
}

class LvalueUses
{
    static ref Int32 At(Int32[] a, Int32 i) => ref a[i];

    static Void Add(ref Int32 v, Int32 n) { v += n; }

    public static void Run()
    {
        Int32[] arr = new Int32[3];
        At(arr, 1) = 5;
        Console.WriteLine(arr[1]);
        At(arr, 1) += 10;
        At(arr, 2)++;
        ++At(arr, 2);
        Console.WriteLine(arr[1] + " " + arr[2]);
        Add(ref At(arr, 0), 7);
        Console.WriteLine(arr[0]);

        Holder2 h = new Holder2();
        h.GetV() = 100;
        h.GetS() = "new";
        h.GetV() *= 2;
        Console.WriteLine(h.V + " " + h.S);

        h.GetP().X = 4;
        h.GetP().Inc();
        P p = new P();
        p.X = 1; p.Y = 2;
        h.GetP() = p;
        h.GetP().Y += 3;
        Console.WriteLine(h.Pt.X + " " + h.Pt.Y);
    }
}



class Buf
{
    Int32[] items = new Int32[5];
    String[] names = new String[3];
    P[] pts = new P[2];
    Int32 single = 4;

    public ref Int32 this[Int32 i] => ref items[i];
    public ref String Name(Int32 i) => ref names[i];
    public ref P Pt(Int32 i) => ref pts[i];
    public ref Int32 Single => ref single;
    public Int32 GetSingle() { return single; }
}

class IndexerUses
{
    static Void Bump(ref Int32 v) { v += 100; }

    public static void Run()
    {
        Buf b = new Buf();
        b[1] = 5;
        b[1] += 10;
        b[2]++;
        ++b[2];
        Console.WriteLine(b[1] + " " + b[2]);
        Bump(ref b[3]);
        Console.WriteLine(b[3]);

        ref Int32 r = ref b[4];
        r = 40;
        Console.WriteLine(b[4]);

        b.Single = 9;
        b.Single *= 2;
        Console.WriteLine(b.Single + " " + b.GetSingle());
        Int32 x = b[1] + b.Single;
        Console.WriteLine(x);

        b.Name(0) = "n0";
        Console.WriteLine(b.Name(0));
        b.Pt(1).X = 7;
        b.Pt(1).Inc();
        Console.WriteLine(b.Pt(1).X);
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        ReadUses.Run();
        LvalueUses.Run();
        IndexerUses.Run();
    }
}
