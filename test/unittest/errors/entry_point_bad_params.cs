import System;
using System;
/* EXPECT_ERROR the entry point method can have no parameters, or only */
/* EXPECT_CODE AP2604 */
class Program
{
    [EntryPoint] public static void Main(Int32 count)
    {
    }
}
