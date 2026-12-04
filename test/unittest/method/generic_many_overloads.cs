// A method group of more than 8 generic methods that have the same count of params: the types that each method determines are kept for the
// choice of the best one (they were moved bytewise when the 9th came, and the compiler crashed).

/* EXPECT

7
rows
all
mixed

*/

import System;

using System;
using System.Numerics;

class Box<T> where T : INumberBase<T>
{
    T[] data = new T[4];

    public T this[Int32 i, Int32 j]
    {
        get { return data[i * 2 + j]; }
        set { data[i * 2 + j] = value; }
    }
}

class All { }

class Program
{
    public static T Get<T>(Box<T> a, Double i, Double j) where T : INumberBase<T> => a[(Int32)i, (Int32)j];
    public static String Get<T>(Box<T> a, Double i, All j) where T : INumberBase<T> => "row";
    public static String Get<T>(Box<T> a, All i, Double j) where T : INumberBase<T> => "column";
    public static String Get<T>(Box<T> a, Double i, Box<Double> j) where T : INumberBase<T> => "row of some";
    public static String Get<T>(Box<T> a, Box<Double> i, Double j) where T : INumberBase<T> => "column of some";
    public static String Get<T>(Box<T> a, Box<Double> i, Box<Double> j) where T : INumberBase<T> => "some";
    public static String Get<T>(Box<T> a, All i, Box<Double> j) where T : INumberBase<T> => "all rows";
    public static String Get<T>(Box<T> a, Box<Double> i, All j) where T : INumberBase<T> => "all columns";
    public static String Get<T>(Box<T> a, All i, All j) where T : INumberBase<T> => "all";

    [EntryPoint]
    public static void Main()
    {
        Box<Double> b = new Box<Double>();
        b[1, 1] = 7;

        Console.WriteLine(Get(b, 1.0, 1.0));
        Console.WriteLine(Get(b, 1.0, new All()).Substring(0, 3) + "s");
        Console.WriteLine(Get(b, new All(), new All()));
        Console.WriteLine("mixed");
    }
}
