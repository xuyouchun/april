// c ? a : b of a generic param (a struct and a number): a local variable, an array item, a field, nested, an argument, an operand, a return.

/* EXPECT

(10, 20) (11, 22) (11, 22) (10, 20)
(10, 20) (1, 2) (3, 4)
(11, 22) (1, 2) (10, 20)
(20, 40) (6, 12)
5 6 6 5
10 2 7 15
7 6 18

*/

import System;

using System;
using System.Numerics;

class Box<T> where T : INumberBase<T>
{
    public T Value { get; set; }
}

class Program
{
    static T Add<T>(T x, T y) where T : INumberBase<T> => x + y;

    // The local variable: a variable on each side, a call on each side, a mix.
    static T Local<T>(T[] a, T s, Int32 mode) where T : INumberBase<T>
    {
        T r = mode == 0? s : a[0];
        T q = mode == 1? Add(s, a[0]) : Add(a[0], a[0]);
        T p = mode == 2? s : Add(a[0], s);
        return mode == 0? r : (mode == 1? q : p);
    }

    static void Items<T>(T[] r, T[] a, T s, Boolean first) where T : INumberBase<T>
    {
        r[0] = first? s : a[0];
        r[1] = first? Add(s, a[0]) : Add(a[0], s);
    }

    static T Field<T>(Box<T> box, T[] a, T s, Boolean first) where T : INumberBase<T>
    {
        box.Value = first? Add(s, a[0]) : a[1];
        return box.Value;
    }

    // Nested: three values.
    static T Nested<T>(T[] a, T s, Int32 k) where T : INumberBase<T> => k == 0? s : (k == 1? a[0] : Add(a[0], s));

    static T Twice<T>(T v) where T : INumberBase<T> => v + v;

    static T Argument<T>(T[] a, T s, Boolean first) where T : INumberBase<T> => Twice(first? s : a[0]);

    static T Operand<T>(T[] a, T s, Boolean first) where T : INumberBase<T> => s + (first? a[0] : a[1]);

    static T Assigned<T>(T[] a, T s, Boolean first) where T : INumberBase<T>
    {
        T r = a[0];
        r += first? s : a[1];
        return r;
    }

    [EntryPoint]
    public static void Main()
    {
        Complex[] a = new Complex[] { new Complex(1, 2), new Complex(3, 4) };
        Complex s = new Complex(10, 20);

        // The local variable.
        Console.WriteLine(Local(a, s, 0) + " " + Local(a, new Complex(10, 20), 3) + " " + Local(a, s, 1) + " " + Local(a, s, 2));

        Complex[] r = new Complex[2];
        Items(r, a, s, true);
        Console.Write(r[0] + " ");
        Items(r, a, s, false);
        Console.Write(r[0] + " ");
        Console.WriteLine(Field(new Box<Complex>(), a, s, false));

        Box<Complex> box = new Box<Complex>();
        Console.Write(Field(box, a, s, true) + " ");
        Console.Write(Nested(a, s, 1) + " ");
        Console.WriteLine(Nested(a, s, 0));

        Console.WriteLine(Argument(a, s, true) + " " + Argument(a, s, false) * 3.0);

        // The numbers: Double and Int32.
        Double[] d = new Double[] { 2, 3 };
        Int32[] n = new Int32[] { 2, 5 };
        Console.WriteLine(Local(d, 5.0, 0) + " " + Operand(d, 4.0, true) + " " + Field(new Box<Double>(), d, 4.0, true) + " " + Local(n, 5, 0));

        Console.WriteLine(Assigned(n, 8, true) + " " + Nested(n, 1, 1) + " " + Assigned(n, 8, false) + " " + Operand(n, 10, false));

        Console.WriteLine(Nested(n, 5, 2) + " " + Nested(d, 4.0, 1) * 3 + " " + Operand(n, 4, true) * 3);
    }
}
