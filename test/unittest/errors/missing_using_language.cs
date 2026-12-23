/* EXPECT_ERROR "from" is a keyword of the language lq: add `using language lq;` */
/* EXPECT_CODE AP0009 */
/* EXPECT_AT 19:20 */
/* EXPECT_NOT (is not defined|expected "[(,)]"|more on this line) */

import System;

using System;
using System.Collections;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        List<int> items = new List<int>();
        items.Add(1);

        var list = from it in items where it > 1 select it;
    }
}
