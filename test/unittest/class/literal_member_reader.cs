// The language literals reads its forms as a member of the file (its reader gives them, the reader of cs leaves them), also when it is before cs.
// A sign that follows a name is the operator, not the sign of the number; the forms are read in the holes of a string too.

/* EXPECT

5
2
-5
5
3
a 3 b
hex AQID
done
*/

import System; using language literals; using language csharp;

using System;
using System.Numerics;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        BigInteger x = 10n;
        Console.WriteLine(x -5n);
        Console.WriteLine(x - 8n);
        Console.WriteLine(-5n);
        Console.WriteLine(x -5n);

        Console.WriteLine("abc"u8.Length);
        Console.WriteLine($"a {"xyz"u8.Length} b");
        Console.WriteLine("hex " + Convert.ToBase64String("010203"hex));
        Console.WriteLine("done");
    }
}
