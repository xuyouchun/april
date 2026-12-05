// The language sci: a lambda that has statements, x => { let y = x * 2; y + 1 }: the value is the last expression or a `return`.

/* EXPECT

12 True 1.5
True True
True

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
        // A variable, a return, a loop in the body.
        Console.WriteLine(<%sci quad(x => { let y = x * x; y + 1 }, 0, 3) %> + " "
                          + <%sci abs(fzero(x => { let y = x ^ 2; return y - 2; }, 0, 2) - sqrt(2)) < 1e-9 %> + " "
                          + <%sci quad(x => { let s = 0; for k in 0 .. 3 { s += x; } s }, 0, 1) %>);

        // Two params, and a body that sees the variables around it.
        Console.WriteLine(<%sci let [t, y] = ode((t, y) => { let d = [y[1], -y[0]]; d }, 0, 1.5707963267948966, [0, 1]); abs(y[end - 1, 0] - 1) < 1e-4 %> + " "
                          + <%sci let k = 3; abs(quad(x => { let z = k * x; z }, 0, 2) - 6) < 1e-9 %>);

        // A lambda of one expression is as it was.
        Console.WriteLine(<%sci abs(quad(x => x * 3, 0, 1) - 1.5) < 1e-9 %>);
    }
}
