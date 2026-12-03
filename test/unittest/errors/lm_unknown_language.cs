import System;
using System;
/* EXPECT_ERROR unknown embedded language "loomy" */
/* EXPECT_CODE AP0030 */
class Program
{
    [EntryPoint] public static void Main() { Int32 s = <%loomy par xs | sum %>; }
}
