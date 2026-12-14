/* EXPECT_ERROR the text is not a date and a time */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "2024-01-02T10:30"dt;
    }
}
