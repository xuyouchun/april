// Local functions can be called before their declaration. The call is a call of the method of the function: the environment of the function
// (the variables that it uses) is made at the call. In another function the callee's environment is made from the one of the caller (it
// has the variables of the callee too: functions that use variables can call each other); in an iterator or a method that awaits a function has to be declared before it is called (AP5209, errors/local_function_called_early.cs).

/* EXPECT

forward 15 16 8 120 16
mutual True True False
instance 108 16
generic s 3
capturing 202 23
chain 13 18
members 113 218 2 101 4

*/

import System;
using System;
using System.Collections;

class Program
{
    Int32 bias = 100;

    static String Forward()
    {
        Int32 total = 10;
        String r = Add(5) + " " + Add(1) + " " + Twice(4) + " " + Fact(5);
        return r + " " + total;

        Int32 Add(Int32 x) { total += x; return total; }
        Int32 Twice(Int32 x) => x * 2;
        Int32 Fact(Int32 n) => n <= 1 ? 1 : n * Fact(n - 1);
    }

    static String Mutual()
    {
        return IsEven(10) + " " + IsOdd(7) + " " + IsEven(3);

        Boolean IsEven(Int32 n) => n == 0 || IsOdd(n - 1);
        Boolean IsOdd(Int32 n) => n != 0 && IsEven(n - 1);
    }

    // Functions that use variables call each other: the environment of the callee is made in the caller, from its own.
    static String Capturing()
    {
        Int32 step = 3;
        Int32 count = 0;
        return Down(10) + " " + count;

        Int32 Down(Int32 n) { count += 1; return n <= 0 ? 0 : Other(n - step) + 1; }
        Int32 Other(Int32 n) { count += 10; return n <= 0 ? 0 : Down(n - step) + 100; }
    }

    static String Chain(Int32 k)
    {
        Int32 offset = 7;
        return A(1) + " " + B(2);

        Int32 A(Int32 x) => C(x) + k;
        Int32 B(Int32 x) => C(x) * 2;
        Int32 C(Int32 x) => x + offset;
    }

    // Functions that use variables and members of the object call each other.
    Int32 hits = 0;

    String Members(Int32 k)
    {
        Int32 offset = 7;
        String r = A(1) + " " + B(2) + " " + hits;
        hits = 0;
        return r + " " + P(3) + " " + hits;

        Int32 A(Int32 x) => C(x) + k;
        Int32 B(Int32 x) { return C(x) * 2; }
        Int32 C(Int32 x) { hits += 1; return x + offset + bias; }
        Int32 P(Int32 x) { hits += offset - 6; return x <= 0 ? bias : Q(x - 1); }
        Int32 Q(Int32 x) { hits += offset - 6; return x <= 0 ? bias + 1 : P(x - 1); }
    }

    String Instance(Int32 k)
    {
        return Biased(k) + " " + Plain(k);

        Int32 Biased(Int32 x) => x + bias + k;
        Int32 Plain(Int32 x) => x * x;
    }

    static String Generic<T>(T v)
    {
        return Keep(v) + " " + Count(2);

        T Keep(T x) => x;
        Int32 Count(Int32 n) => n + 1;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("forward " + Forward());
        Console.WriteLine("mutual " + Mutual());
        Console.WriteLine("instance " + new Program().Instance(4));
        Console.WriteLine("generic " + Generic<String>("s"));
        Console.WriteLine("capturing " + Capturing());
        Console.WriteLine("chain " + Chain(5));
        Console.WriteLine("members " + new Program().Members(5));
    }
}
