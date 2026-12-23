/* EXPECT_ERROR \(and \d+ more on this line\) */
/* EXPECT_CODE AP0003 */
/* EXPECT_NOT (is not defined|expected "[(,)]") */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        int a = 1;
        var b = a ?? ?? ?? ( ,, ) ;
        Console.WriteLine(a);
    }
}
