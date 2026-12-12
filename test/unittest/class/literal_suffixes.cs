// The suffixes of the language literals: strings ("abc"u8, d, t, ts, dt, guid, v, uri, hex, b64, re) and numbers (1.5f16, 2i, 123i128, 123u128, 123n),
// and the escapes \xHH and \e.

/* EXPECT

3 97 98 99
2024-01-02
10:30:00
1.02:03:04
2024-01-02T10:30:00
6f9619ff-8b86-d011-b42d-00c04fc964ff
1.2.3
http://example.com/a
3 10 255 0
3 1 2 3
True False
1.5
(0, 2.5)
170141183460469231731687303715884105727
-170141183460469231731687303715884105728
340282366920938463463374607431768211455
123456789012345678901234567890
-5
AA!
27 65
done
*/

import System; using language literals;

using System;
using System.Text.RegularExpressions;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        ReadOnlySpan<UInt8> u = "abc"u8;
        Console.WriteLine(u.Length + " " + u[0] + " " + u[1] + " " + u[2]);

        Console.WriteLine("2024-01-02"d.ToString("yyyy-MM-dd"));
        Console.WriteLine("10:30"t.ToString("HH:mm:ss"));
        Console.WriteLine("1.02:03:04"ts);
        Console.WriteLine("2024-01-02T10:30:00"dt.ToString("yyyy-MM-ddTHH:mm:ss"));
        Console.WriteLine("6f9619ff-8b86-d011-b42d-00c04fc964ff"guid);
        Console.WriteLine("1.2.3"v);
        Console.WriteLine("http://example.com/a"uri);

        UInt8[] h = "0aff00"hex;
        Console.WriteLine(h.Length + " " + h[0] + " " + h[1] + " " + h[2]);
        UInt8[] b = @"AQID"b64;
        Console.WriteLine(b.Length + " " + b[0] + " " + b[1] + " " + b[2]);

        Regex r = @"^\d+$"re;
        Console.WriteLine(r.IsMatch("123") + " " + r.IsMatch("12a"));

        Half half = 1.5f16;
        Console.WriteLine(half == (Half)1.5 ? "1.5" : "bad");
        var z = 2.5i;
        Console.WriteLine("(" + z.Real + ", " + z.Imaginary + ")");

        Int128 maxi = 170141183460469231731687303715884105727i128;
        Console.WriteLine(maxi);
        Int128 mini = -170141183460469231731687303715884105728i128;
        Console.WriteLine(mini);
        UInt128 maxu = 340282366920938463463374607431768211455u128;
        Console.WriteLine(maxu);
        var big = 123456789012345678901234567890n;
        Console.WriteLine(big);
        Console.WriteLine(-5n);

        Console.WriteLine("\x41\x41\x21");
        Console.WriteLine((Int32)"\e"[0] + " " + (Int32)'\x41');
        Console.WriteLine("done");
    }
}
