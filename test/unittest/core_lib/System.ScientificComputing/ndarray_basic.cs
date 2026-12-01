// NDArray<T>: making, the shape, the views (reshape, transpose, slice, row, column), the operators with broadcasting, the sums.

/* EXPECT

(2, 3) 2 6
[[0, 1, 2],
[3, 4, 5]]
[[0, 3],
[1, 4],
[2, 5]]
1 4
[3, 4, 5]
[1, 4]
[[0, 2],
[3, 5]]
[[10, 11, 12],
[13, 14, 15]]
[[0, 1, 4],
[0, 4, 10]]
15 [3, 5, 7] [3, 12]
2.5 [1.5, 2.5]
[[1, 0],
[0, 1]]
True False

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        NDArray<Int32> a = NDArray<Int32>.Range(6).Reshape(2, 3);
        Console.WriteLine(ShapeText(a) + " " + a.Rank + " " + a.Length);
        Console.WriteLine(a);

        NDArray<Int32> t = a.Transpose();
        Console.WriteLine(t);
        Console.WriteLine(t[1, 0] + " " + t[1, 1]);

        // The views share the data: a row is a view of the matrix.
        Console.WriteLine(a.Row(1));
        Console.WriteLine(a.Column(1));
        Console.WriteLine(a.Slice(1, 0, 2, 2));

        // The shapes are broadcast: a row (3) is added to each row of the matrix (2, 3).
        NDArray<Int32> row = NDArray<Int32>.FromArray(new Int32[] { 10, 10, 10 }, 3);
        Console.WriteLine(a + row);

        NDArray<Int32> b = NDArray<Int32>.Range(3);
        Console.WriteLine(a * b);

        Console.WriteLine(a.Sum() + " " + a.Sum(0) + " " + a.Sum(1));

        NDArray<Double> d = NDArray<Double>.FromArray(new Double[] { 1, 2, 3, 4 }, 2, 2);
        Console.WriteLine(d.Mean() + " " + (d.Sum(0) / 2.0 - 0.5));
        Console.WriteLine(NDArray<Int32>.Identity(2));

        NDArray<Int32> copy = a.Copy();
        copy[0, 0] = 99;
        Console.WriteLine(a.Equals(NDArray<Int32>.Range(6).Reshape(2, 3)) + " " + a.Equals(copy));
    }

    static String ShapeText(NDArray<Int32> a)
    {
        return "(" + a.Dimension(0) + ", " + a.Dimension(1) + ")";
    }
}
