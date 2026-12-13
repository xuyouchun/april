// Local functions: T F(P p) body; in a method. The function has no static: it is a lambda that is made where the function is, it sees the
// variables of the method (and shares them), the members of the object, the functions that were declared before it, and itself.

/* EXPECT

plain 49 5
log hi
captured 215
recursion 120 55
chain 30
nested 17
passed 9 16
generic 7 s
modified 3 6
state 1 2 3
static 42
later 12
instance 14 110 5
done

*/

import System;

using System;
using System.Collections;
using System.Threading.Tasks;
using language async;
using language csharp;

class Program
{
    Int32 bias = 100;

    static Int32 Apply(Delegate<Int32, Int32> f, Int32 v) { return f(v); }

    // A function that uses nothing of the method.
    static void Plain()
    {
        Int32 Square(Int32 x) => x * x;
        Int32 Add(Int32 a, Int32 b) { return a + b; }
        void Log(String m) { Console.WriteLine("log " + m); }

        Console.WriteLine("plain " + Square(7) + " " + Add(2, 3));
        Log("hi");
    }

    // The variables and the params of the method, and a member of the object.
    Int32 Captured(Int32 k)
    {
        Int32 total = 0;
        void Add(Int32 x) { total += x + bias + k; }
        Int32 Twice(Int32 x) => x * 2;

        Add(1);
        Add(Twice(2));
        return total;
    }

    // A function calls itself, and a function calls the ones that are before it.
    static Int32 Factorial(Int32 n)
    {
        Int32 Go(Int32 m) => m <= 1 ? 1 : m * Go(m - 1);
        return Go(n);
    }

    static Int32 Fibonacci(Int32 n)
    {
        Int32 Fib(Int32 m) { if (m < 2) return m; return Fib(m - 1) + Fib(m - 2); }
        return Fib(n);
    }

    static Int32 Chain()
    {
        Int32 A(Int32 x) => x + 1;
        Int32 B(Int32 x) => A(x) * 10;
        return B(2);
    }

    // A function in a function, that uses the variables of both.
    static Int32 Nested(Int32 n)
    {
        Int32 outer = n;

        Int32 Outer(Int32 x)
        {
            Int32 inner = x + 1;
            Int32 Inner(Int32 y) => y + inner + outer;
            return Inner(x);
        }

        return Outer(5);
    }

    // The function is a delegate: it is passed, and it is returned.
    static Delegate<Int32, Int32> Maker(Int32 d)
    {
        Int32 Plus(Int32 x) => x + d;
        return Plus;
    }

    static String Passed()
    {
        Int32 Triple(Int32 x) => x * 3;
        Delegate<Int32, Int32> made = Maker(5);
        return Apply(Triple, 3) + " " + Apply(made, 11);
    }

    // A generic method.
    static String Generic<T>(T v, Int32 n)
    {
        T Keep(T x) => x;
        Int32 Count(Int32 k) => k + 1;
        return Count(n * 3) + " " + Keep(v);
    }

    // The function changes a variable, the method sees it.
    static String Modified()
    {
        Int32 count = 0;
        void Bump() { count += 3; }
        Bump();
        Int32 first = count;
        Bump();
        return first + " " + count;
    }

    // An iterator, and a method that awaits.
    static IEnumerable<Int32> State()
    {
        Int32 seen = 0;
        Int32 Next() { seen += 1; return seen; }
        yield return Next();
        yield return Next();
        yield return Next();
    }

    static Task<Int32> Later()
    {
        Int32 total = 0;
        void Add(Int32 x) { total += x; }
        await Task.Run(() => 1);
        Add(5);
        Add(7);
        return total;
    }

    // A function of an instance method: it is a static method when it uses nothing of the object, an instance one when it uses a member.
    String Instance(Int32 k)
    {
        Int32 Square(Int32 x) => x * x;
        Int32 Biased(Int32 x) => x + bias;
        Int32 Plus(Int32 a, Int32 b) { return a + b; }
        return (Square(k) - 2) + " " + Biased(k - 4 + 10) + " " + Plus(2, 3);
    }

    [EntryPoint]
    public static void Main()
    {
        Plain();
        Console.WriteLine("captured " + new Program().Captured(5));
        Console.WriteLine("recursion " + Factorial(5) + " " + Fibonacci(10));
        Console.WriteLine("chain " + Chain());
        Console.WriteLine("nested " + Nested(6));
        Console.WriteLine("passed " + Passed());
        Console.WriteLine("generic " + Generic<String>("s", 2));
        Console.WriteLine("modified " + Modified());

        String text = "state";
        foreach (Int32 x in State()) text += " " + x;
        Console.WriteLine(text);

        // The function of the entry point.
        Int32 Answer() => 42;
        Console.WriteLine("static " + Answer());

        Console.WriteLine("later " + Later().GetAwaiter().GetResult());
        Console.WriteLine("instance " + new Program().Instance(4));
        Console.WriteLine("done");
    }
}
