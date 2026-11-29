// Decimal as .NET has it: a mantissa of 96 bits, a sign and a scale from 0 to 28; the results of the operations keep the digits (the
// scale of the operands), the digits that do not fit are rounded to the even, and the division gives as many digits as the mantissa has room for.

/* EXPECT

limits 79228162514264337593543950335 -79228162514264337593543950335
divide 0.3333333333333333333333333333 0.6666666666666666666666666667 33.333333333333333333333333333 5 2.5
scales 1.50 0.3 0.10 0.01 0.30 1
tiny 0.0000000000000000000000000000
overflow 79228162514264337593543950334 True True
remainder 1.5 -1.5 1.0
round 2 4 2.34 -2 3 2.6
cut -1 -2 -1 1
double 0.1 0.333333333333333 0.3 1234.5678 0.00000000000000000001 123456789012346000
integers -9223372036854775808 18446744073709551615 1234 -9 True
text -12.340 1000 1234.50 1234.57 1,234,567.9 1.5000
compare True True True True
bits 150 131072 -1 True

*/

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("limits " + Decimal.MaxValue + " " + Decimal.MinValue);

        Console.WriteLine("divide " + (1m / 3m) + " " + (2m / 3m) + " " + (100m / 3m) + " " + (10m / 2m) + " " + (10m / 4m));

        Console.WriteLine("scales " + (1.5m * 1.0m) + " " + (0.1m + 0.2m) + " " + (1.10m - 1m) + " " + (0.1m * 0.1m) + " " + (0.10m + 0.20m) + " " + (1.5m + 0.5m).Scale);

        Console.WriteLine("tiny " + (0.0000000000000000000000000001m * 0.1m));

        Boolean up = false, down = false;
        try { Decimal plus = 79228162514264337593543950335m + 0.5m; }
        catch (OverflowException) { up = true; }

        try { Decimal quotient = 79228162514264337593543950335m / 0.1m; }
        catch (OverflowException) { down = true; }

        Console.WriteLine("overflow " + (79228162514264337593543950334m + 0.5m) + " " + up + " " + down);

        Console.WriteLine("remainder " + (5.5m % 2m) + " " + (-5.5m % 2m) + " " + (10m % 3.0m));

        Console.WriteLine("round " + Decimal.Round(2.5m) + " " + Decimal.Round(3.5m) + " " + Decimal.Round(2.345m, 2) + " " + Decimal.Round(-2.5m) + " "
                          + Decimal.Round(2.5m, MidpointRounding.AwayFromZero) + " " + Math.Round(2.55m, 1, MidpointRounding.AwayFromZero));

        Console.WriteLine("cut " + Decimal.Truncate(-1.99m) + " " + Decimal.Floor(-1.5m) + " " + Decimal.Ceiling(-1.5m) + " " + Decimal.Floor(1.50m));

        Console.WriteLine("double " + (Decimal)0.1 + " " + (Decimal)(1.0 / 3.0) + " " + (Decimal)(0.1 + 0.2) + " " + (Decimal)1234.5678 + " " + (Decimal)1e-20 + " "
                          + (Decimal)123456789012345678.0);

        Console.WriteLine("integers " + (Decimal)Int64.MinValue + " " + (Decimal)UInt64.MaxValue + " " + (Int32)1234.9m + " " + (Int64)(-9.9m) + " "
                          + ((Double)1.5m == 1.5));

        Decimal f1 = 1234.5m, f2 = 1234.565m, f3 = 1234567.891m, f5 = 1.5m;
        Console.WriteLine("text " + Decimal.Parse("  -12.340 ") + " " + Decimal.Parse("1e3") + " " + f1.ToString("F2") + " " + f2.ToString("F2") + " " + f3.ToString("N1") + " "
                          + f5.ToString("F4"));

        Decimal one = 1.0m, oneToo = 1.00m;
        Console.WriteLine("compare " + (one == oneToo) + " " + (one.GetHashCode() == oneToo.GetHashCode()) + " " + (Decimal.MinValue < Decimal.MaxValue) + " "
                          + (0m == -0m));

        Int32[] bits = Decimal.GetBits(1.50m);
        Console.WriteLine("bits " + bits[0] + " " + bits[3] + " " + Decimal.GetBits(Decimal.MaxValue)[2] + " " + (new Decimal(Decimal.GetBits(-1.5m)) == -1.5m));
    }
}
