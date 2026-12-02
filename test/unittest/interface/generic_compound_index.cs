// x op= y and x++ of an indexer or of a property of a generic type, in a method of a generic param (a number and a struct).

/* EXPECT

39 12 7
(-11, 18) (4, 8) (3, 4)
18 8 5
33 5753
(11, 22) (1309, 2222)
22 5753

*/

import System;

using System;
using System.Numerics;

class Box<T> where T : INumberBase<T>
{
    T[] d = new T[6];

    public T this[Int32 i]
    {
        get { return d[i]; }
        set { d[i] = value; }
    }

    public T this[Int32 i, Int32 j]
    {
        get { return d[i * 2 + j]; }
        set { d[i * 2 + j] = value; }
    }

    public T P { get; set; }
}

class Program
{
    static T Ops<T>(Box<T> b, T f) where T : INumberBase<T>
    {
        b[1] = f;
        b[1] += f;
        b[1] -= f;
        b[1] *= f;

        b[1, 0] = f;
        b[1, 0] *= f;
        b[1, 0] += f;

        b.P = f;
        b.P += f;
        b.P *= f;

        return b[1] + b[1, 0] + b.P;
    }

    // The value is read after the assignment.
    static T Value<T>(Box<T> b, T f) where T : INumberBase<T>
    {
        b[0] = f;
        b[0] += f;
        T r = b[0];
        return r + b[0];
    }

    static T Steps<T>(Box<T> b, T f) where T : INumberBase<T>
    {
        b[2] = f;
        b[2]++;
        ++b[2];
        b.P = f;
        b.P--;

        return b[2] + b.P;
    }

    // The value of the assignment is an operand (and the old value of x++).
    static T Operand<T>(Box<T> b, T f) where T : INumberBase<T>
    {
        T r = (b[0] = f);
        T s = (b.P = f + f);
        T u = (r = s);
        T w = (b[1] += f);
        return r + s + u + w + (b[2] = f) + (b.P += f);
    }

    static T Postfix<T>(Box<T> b, T f) where T : INumberBase<T>
    {
        b[2] = f;
        b.P = f;
        T r = b[2]++;
        T s = ++b[2];
        T t = b.P--;
        T u = --b.P;

        return r * T.CreateChecked(1000) + s * T.CreateChecked(100) + t * T.CreateChecked(10) + u;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Ops(new Box<Double>(), 3.0) + " " + Value(new Box<Double>(), 3.0) + " " + Steps(new Box<Double>(), 3.0));
        Console.WriteLine(Ops(new Box<Complex>(), new Complex(1, 2)) + " " + Value(new Box<Complex>(), new Complex(1, 2)) + " " + Steps(new Box<Complex>(), new Complex(1, 2)));
        Console.WriteLine(Ops(new Box<Int32>(), 2) + " " + Value(new Box<Int32>(), 2) + " " + Steps(new Box<Int32>(), 2));
        Console.WriteLine(Operand(new Box<Double>(), 3.0) + " " + Postfix(new Box<Double>(), 5.0));
        Console.WriteLine(Operand(new Box<Complex>(), new Complex(1, 2)) + " " + Postfix(new Box<Complex>(), new Complex(1, 2)));
        Console.WriteLine(Operand(new Box<Int32>(), 2) + " " + Postfix(new Box<Int32>(), 5));
    }
}
