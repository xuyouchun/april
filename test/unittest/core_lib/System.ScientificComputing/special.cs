// Special functions: gamma, beta, digamma, erf, erfc, erfinv, the incomplete gamma and beta functions, factorials.

/* EXPECT

True True True True True True
True True True True True
True True True True True True
True True True True True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.SpecialFunctions;

class Program
{
    // The relative difference is small.
    static Boolean Rel(Double a, Double b, Double tolerance)
    {
        return Math.Abs(a - b) <= tolerance * Math.Abs(b);
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Rel(Special.Gamma(0.5), 1.7724538509055159, 1e-14) + " " + Rel(Special.Gamma(5.0), 24.0, 1e-14) + " "
                + Rel(Special.Gamma(10.5), 1133278.3889487855, 1e-13) + " " + Rel(Special.Gamma(-1.5), 2.3632718012073547, 1e-13) + " "
                + Rel(Special.LogGamma(100.0), 359.1342053695754, 1e-14) + " " + Rel(Special.Gamma(30.0), 8.841761993739702e30, 1e-13));

        Console.WriteLine(Rel(Special.Beta(2.0, 3.0), 1.0 / 12, 1e-13) + " " + Rel(Special.Digamma(1.0), -0.5772156649015329, 1e-13) + " "
                + Rel(Special.Digamma(0.5), -1.9635100260214235, 1e-13) + " " + (Special.Binomial(10, 3) == 120) + " " + (Special.Factorial(20) == 2432902008176640000.0));

        Console.WriteLine(Rel(Special.Erf(0.5), 0.5204998778130465, 1e-14) + " " + Rel(Special.Erf(1.0), 0.8427007929497149, 1e-14) + " "
                + Rel(Special.Erf(-2.0), -0.9953222650189527, 1e-14) + " " + Rel(Special.Erfc(2.0), 0.004677734981047266, 1e-13) + " "
                + Rel(Special.Erfc(5.0), 1.5374597944280349e-12, 1e-12) + " " + Rel(Special.Erfc(10.0), 2.088487583762545e-45, 1e-11));

        Double inverse = Special.ErfInv(0.5);
        Console.WriteLine(Rel(inverse, 0.4769362762044699, 1e-13) + " " + Rel(Special.ErfInv(Special.Erf(1.3)), 1.3, 1e-13) + " "
                + Rel(Special.GammaP(0.5, 2.0), 0.9544997361036416, 1e-13) + " " + (Rel(Special.GammaQ(3.0, 2.0), 5 * Math.Exp(-2.0), 1e-13) && Rel(Special.BetaI(2.0, 3.0, 0.4), 0.5248, 1e-13))
                + " " + (Math.Abs(Special.BetaI(2.5, 1.5, 0.3) + Special.BetaI(1.5, 2.5, 0.7) - 1) < 1e-13));
    }
}
