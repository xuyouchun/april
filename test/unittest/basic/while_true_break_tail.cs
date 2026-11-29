// A loop that has no condition (while (true), for (;;), do { } while (true)) and ends by a break: the code that follows it is run, and a method
// that is void and ends after such a loop returns (the exit type of the loop had no "pass", so the method had no return and went on to the next code).

/* EXPECT

while 3 done
for 4 done
do 2 done
nested 5 15

*/

import System;

using System;

class Program
{
    static Int32 count;

    static Void WhileBreak()
    {
        Int32 n = 0;
        while (true)
        {
            if (n >= 3)
                break;

            if (n < 0)
                throw new Exception("never");

            n++;
        }

        count = n;
        Console.WriteLine("while " + n + " done");
    }

    static Void ForBreak()
    {
        Int32 n = 0;
        for (;;)
        {
            n++;

            if (n == 4)
                break;

            if (n < 0)
                throw new Exception("never");
        }

        count = n;
        Console.WriteLine("for " + n + " done");
    }

    static Void DoBreak()
    {
        Int32 n = 0;
        do
        {
            n++;

            if (n == 2)
                break;

            if (n < 0)
                throw new Exception("never");
        }
        while (true);

        count = n;
        Console.WriteLine("do " + n + " done");
    }

    static Void Nested()
    {
        Int32 a = 0;
        Int32 b = 0;
        while (true)
        {
            a++;

            while (true)
            {
                b++;

                if (b % 3 == 0)
                    break;

                if (b < 0)
                    throw new Exception("never");
            }

            if (a == 5)
                break;
        }

        Console.WriteLine("nested " + a + " " + b);
    }

    [EntryPoint]
    public static void Main()
    {
        WhileBreak();
        ForBreak();
        DoBreak();
        Nested();
    }
}
