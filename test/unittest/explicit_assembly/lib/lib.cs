import System;
using System;

namespace Calc
{
    public interface I { String F(); }
    public interface J { String F(); }

    // Both a public F() and an explicit I.F().
    public class A : I
    {
        public String F() { return "public"; }
        String I.F() { return "explicit"; }
    }

    // Only an explicit I.F().
    public class C : I
    {
        String I.F() { return "explicit-only"; }
    }
}
