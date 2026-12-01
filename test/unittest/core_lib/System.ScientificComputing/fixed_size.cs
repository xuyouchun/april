// Vec<T, N> and Mat<T, R, C>: the sizes are in the types, the items are in the variable.

/* EXPECT

<5, 7, 9> 32 <2, 4, 6> <-1, -2, -3>
[[1, 2, 3],
[4, 5, 6]]
[[1, 4],
[2, 5],
[3, 6]]
[[14, 32],
[32, 77]]
<14, 32>
[[1, 0],
[0, 1]]
2 3 2 3
True True
[[14, 32],
[32, 77]]

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Vec<Int32, 3> a = Vec<Int32, 3>.FromArray(new Int32[] { 1, 2, 3 });
        Vec<Int32, 3> b = Vec<Int32, 3>.FromArray(new Int32[] { 4, 5, 6 });
        Console.WriteLine((a + b) + " " + a.Dot(b) + " " + a * 2 + " " + -a);

        Mat<Int32, 2, 3> m = Mat<Int32, 2, 3>.FromArray(new Int32[] { 1, 2, 3, 4, 5, 6 });
        Console.WriteLine(m);
        Console.WriteLine(m.Transpose());

        // 2 x 3 times 3 x 2: the sizes are checked by the compiler.
        Mat<Int32, 3, 2> t = m.Transpose();
        Console.WriteLine(m.Multiply(t.Transpose().Transpose()));
        Console.WriteLine(m.Multiply(Vec<Int32, 3>.FromArray(new Int32[] { 1, 2, 3 })));
        Console.WriteLine(Mat<Int32, 2, 2>.Identity());

        Console.WriteLine(Mat<Int32, 2, 3>.Rows + " " + Mat<Int32, 2, 3>.Columns + " " + Vec<Int32, 2>.Length + " " + Vec<Double, 3>.Length);
        Console.WriteLine(m.Equals(Mat<Int32, 2, 3>.FromArray(new Int32[] { 1, 2, 3, 4, 5, 6 })) + " " + (m.Multiply(t).ToNDArray().Equals(Linalg.MatMul(m.ToNDArray(), t.ToNDArray()))));
        Console.WriteLine(Linalg.MatMul(m.ToNDArray(), t.ToNDArray().Transpose().Transpose()));
    }
}
