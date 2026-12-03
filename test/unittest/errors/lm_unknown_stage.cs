import System;
using System;
using System.Collections;
using System.Threading.Loom;
/* EXPECT_ERROR unexpected token "frobnicate" */
/* EXPECT_CODE AP0006 */
class Program
{
    [EntryPoint] public static void Main()
    {
        List<Int32> xs = new List<Int32>();
        Int32 s = <%lm par xs | frobnicate (x => x) | sum %>;
    }
}
