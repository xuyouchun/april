// The language sci: the functions of the library (statistics, shapes, decompositions, polynomials, interpolation, random numbers).

/* EXPECT

24 [1, 3, 6] [1, 2, 6] [3, 5, 7]
[1, 2, 3, 4, 5] 3 1 3
2 1.4142135623730951 2 True
-1 [-1, 0, 1] 2 [2, 1, 1]
[[0, 1, 2],
[3, 4, 5]]
[[1, 0],
[0, 2]] [1, 4] [[3, 4],
[6, 8]] [0, 0, 1]
[[1, 2, 0, 0],
[3, 4, 0, 0],
[0, 0, 1, 2],
[0, 0, 3, 4]]
[2, 3] [1, 3] [4, 3] 1 2
True True True True True
True 2 [2, 1] 1
True 17 [1, 3, 5]
True
15 [5, 15] 4 4
True True 2 3

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;

class Program
{
    static Boolean Close(Double a, Double b)
    {
        return Math.Abs(a - b) < 1e-9;
    }

    static Boolean Close(NDArray<Double> a, NDArray<Double> b)
    {
        Double[] x = a.ToArray();
        Double[] y = b.ToArray();
        if (x.Length != y.Length)
            return false;

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (Math.Abs(x[k] - y[k]) > 1e-9)
                return false;
        }

        return true;
    }

    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> v = <%sci [3, 1, 2, 5, 4] %>;
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;

        // The statistics.
        Console.WriteLine(<%sci prod([1, 2, 3, 4]) %> + " " + <%sci cumsum([1, 2, 3]) %> + " " + <%sci cumprod([1, 2, 3]) %> + " " + <%sci diff([1, 4, 9, 16]) %>);
        Console.WriteLine(<%sci sort(v) %> + " " + <%sci argmax(v) %> + " " + <%sci argmin(v) %> + " " + <%sci median(v) %>);
        Console.WriteLine(<%sci var([1, 3]) %> + " " + <%sci std([1, 3]) %> + " " + <%sci cov([1, 2, 3], [2, 4, 6]) %> + " " + <%sci corr([1, 2, 3], [2, 4, 7]) > 0.9 %>);
        Console.WriteLine(<%sci sign(-3) %> + " " + <%sci sign([-2, 0, 5]) %> + " " + <%sci mod(-1, 3) %> + " " + <%sci mod([5, -5, 7], 3) %>);

        // The shapes.
        Console.WriteLine(<%sci reshape(0 .. 6, 2, 3) %>);
        Console.WriteLine(<%sci diag([1, 2]) %> + " " + <%sci diag(A) %> + " " + <%sci outer([1, 2], [3, 4]) %> + " " + <%sci cross([1, 0, 0], [0, 1, 0]) %>);
        Console.WriteLine(<%sci kron(eye(2), A) %>);

        // The matrices.
        Console.WriteLine(<%sci sort(real(eig([2, 0; 0, 3]))) %> + " " + <%sci eigsym([2, 1; 1, 2]) %> + " " + <%sci svd([3, 0; 0, 4]) %> + " " + <%sci rank([1, 2; 2, 4]) %> + " " + <%sci cond([1, 0; 0, 2]) %>);
        Console.WriteLine(Close(<%sci pinv([2, 0; 0, 4]) %>, <%sci [0.5, 0; 0, 0.25] %>) + " " + Close(<%sci lstsq([1, 1; 1, 2; 1, 3], [1, 2, 2]) %>, <%sci [2 / 3, 0.5] %>)
                          + " " + Close(<%sci chol([4, 2; 2, 3]) %>, <%sci [2, 0; 1, sqrt(2)] %>) + " " + Close(<%sci expm(zeros(2, 2)) %>, <%sci eye(2) %>)
                          + " " + Close(<%sci sqrtm([4, 0; 0, 9]) %>, <%sci [2, 0; 0, 3] %>));
        Console.WriteLine(<%sci abs(sum(eig([1, 1i; -1i, 1])) - 2) < 1e-12 %> + " " + <%sci len(eig([1, 1i; -1i, 1])) %> + " " + <%sci svd([1i, 0; 0, 2]) %> + " " + <%sci rank([1i, 0; 0, 0]) %>);

        // The polynomials, the interpolation, the integral.
        Console.WriteLine(Close(<%sci polyfit([0, 1, 2, 3], [1, 3, 5, 7], 1) %>, <%sci [1, 2] %>) + " " + <%sci polyval([1, 2, 3], 2) %> + " " + <%sci polyval([1, 2], [0, 1, 2]) %>);
        Console.WriteLine(Close(<%sci sort(real(roots([-6, 11, -6, 1]))) %>, <%sci [1, 2, 3] %>));
        Console.WriteLine(<%sci interp([0, 1, 2], [0, 10, 20], 1.5) %> + " " + <%sci interp([0, 1, 2], [0, 10, 20], [0.5, 1.5]) %> + " " + <%sci trapz([1, 2, 3]) %> + " " + <%sci trapz([0, 2, 4], [0, 1, 2]) %>);

        // The random numbers.
        <%sci seed(7); %>;
        NDArray<Double> x = <%sci rand(3) %>;
        <%sci seed(7); %>;
        NDArray<Double> y = <%sci rand(3) %>;
        NDArray<Double> z = <%sci randn(2, 3) %>;
        Console.WriteLine(<%sci isequal(x, y) %> + " " + <%sci all((x >= 0) & (x < 1)) %> + " " + <%sci rows(z) %> + " " + <%sci cols(z) %>);
    }
}
