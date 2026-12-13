// Local functions called before their declaration, in an iterator and in a method that awaits: the function shares the variables of the
// state machine, and the call makes its environment (see local_function_forward.cs). In a lambda of a state machine the function has to be
// declared before the lambda (errors/local_function_called_early.cs).

/* EXPECT

iterator 7 10 6
plain 8 15
members 105 210
await 5 4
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

    static IEnumerable<Int32> Counter()
    {
        Int32 seen = 0;
        yield return Plain(3);
        yield return Plain(4);
        yield return Twice(3);
        Int32 Plain(Int32 x) { seen += 1; return x * 2 + seen; }
        Int32 Twice(Int32 x) => x * 2;
    }

    static IEnumerable<Int32> Squares()
    {
        yield return Square(2) + 4;
        yield return Square(3) + 6;
        Int32 Square(Int32 x) => x * x;
    }

    IEnumerable<Int32> Members()
    {
        Int32 k = 5;
        yield return Biased(0) + k;
        yield return Biased(5) * 2;
        Int32 Biased(Int32 x) => x + bias;
    }

    static Task<Int32> Later()
    {
        Int32 total = 0;
        await Task.Run(() => 1);
        Add(5);
        return total;
        void Add(Int32 x) { total += x; }
    }

    static Task<Int32> Both(Int32 n)
    {
        Int32 count = 0;
        await Task.Run(() => n);
        Int32 r = Down(n);
        return r + count - n;

        Int32 Down(Int32 m) { count += 1; return m <= 0 ? 0 : Down(m - 1) + 1; }
    }

    [EntryPoint]
    public static void Main()
    {
        String text = "iterator";
        foreach (Int32 x in Counter()) text += " " + x;
        Console.WriteLine(text);

        text = "plain";
        foreach (Int32 x in Squares()) text += " " + x;
        Console.WriteLine(text);

        text = "members";
        foreach (Int32 x in new Program().Members()) text += " " + x;
        Console.WriteLine(text);

        Console.WriteLine("await " + Later().GetAwaiter().GetResult() + " " + Both(3).GetAwaiter().GetResult());
        Console.WriteLine("done");
    }
}
