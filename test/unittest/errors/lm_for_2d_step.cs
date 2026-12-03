import System;
using System;
using System.Threading.Loom;
/* EXPECT_ERROR the ranges of a two dimensional loop have no step */
class Program
{
    static Void A() { }
    [EntryPoint] public static void Main() { <%lm for (i, j) in 0 .. 3 step 2 by 0 .. 3 par { A(); } %>; }
}
