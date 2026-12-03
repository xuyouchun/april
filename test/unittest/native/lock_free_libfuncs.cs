// The functions of the library that do not use the data of the runtime (strings, characters, memory) are called by the threads at the same time, without
// the lock of the runtime; the strings that they make are allocated with it, and the collections that the allocations make stop the other threads.
// The results are those of the interpreter (that runs one thread at a time).

/* EXPECT

sequential 27859316
threads True
shared True

*/

import System;

using System;
using System.Threading;
using System.Threading.Loom;

class Program
{
    // The work of a part: makes strings, reads them, makes more of them from the results. The number is the same whatever the thread is.
    static Int64 Work(Int32 seed)
    {
        Int64 total = 0;
        for (Int32 k = 0; k < 6000; k++)
        {
            String text = "item " + (k + seed) + " of " + (k * 3) + " /" + (k % 7) + "/";
            String upper = text.ToUpper();
            String padded = "  " + upper.Substring(2, 6) + "  ";
            String trimmed = padded.Trim();

            total += text.Length + upper.IndexOf("OF") + trimmed.Length;
            total += text.GetHashCode() % 1000;
            total += (text.Equals(upper) ? 1 : 0) + (upper.Equals(text.ToUpper()) ? 2 : 0);
            total += String.Compare(text, upper) < 0 ? 5 : 7;
            total += text.LastIndexOf('/') + (Char.IsDigit(text[5]) ? 11 : 13);
            total += (k * 0.5).ToString().Length;
        }

        return total;
    }

    [EntryPoint]
    public static void Main()
    {
        Int64 expected = 0;
        for (Int32 part = 0; part < 8; part++)
            expected += Work(part);

        Console.WriteLine("sequential " + expected);

        Int64[] sums = new Int64[8];
        <%lm for part in 0 .. 8 par
        {
            sums[part] = Work(part);
        } %>;

        Int64 total = 0;
        for (Int32 part = 0; part < 8; part++)
            total += sums[part];

        Console.WriteLine("threads " + (total == expected));

        // A string that all the threads read while they make others (the collections must keep it).
        String shared = "shared text " + expected;
        Boolean[] ok = new Boolean[8];
        <%lm for part in 0 .. 8 par
        {
            Boolean same = true;
            for (Int32 k = 0; k < 6000; k++)
            {
                String copy = shared.Substring(0, 6) + shared.Substring(6);
                same = same && copy.Equals(shared) && copy.GetHashCode() == shared.GetHashCode();
            }

            ok[part] = same;
        } %>;

        Boolean all = true;
        for (Int32 part = 0; part < 8; part++)
            all = all && ok[part];

        Console.WriteLine("shared " + all);
    }
}
