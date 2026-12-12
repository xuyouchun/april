// A here document: <<END, the lines of the text, END. The indentation of the line of END is taken off of the lines; there are no escapes and no holes;
// the text has no line end after its last line. `a <<b` is a shift as it was.

/* EXPECT

[line one
  indented \n {x}
last]
[]
[single]
8
done
*/

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String a = <<END
            line one
              indented \n {x}
            last
            END;
        Console.WriteLine("[" + a + "]");

        String b = <<NOTHING
        NOTHING;
        Console.WriteLine("[" + b + "]");

        Console.WriteLine("[" + Pick(<<ONE
single
ONE) + "]");

        Int32 k = 1;
        Int32 END = 3;
        Console.WriteLine(k << END);
        Console.WriteLine("done");
    }

    static String Pick(String s) => s;
}
