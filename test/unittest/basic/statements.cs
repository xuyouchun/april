// Test statements.

/* EXPECT

True
5050
5050
5050
It's 3
3

*/

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // If
        {
            int a = 20, b = 10;
            if (a > b)
            {
                Console.WriteLine("True");
            }
            else
            {
                Console.WriteLine("False");
            }
        }

        // While
        {
            int k = 1, sum = 0;
            while (k <= 100)
            {
                sum += k;
                k++;
            }

            Console.WriteLine(sum);
        }

        // Do while.
        {
            int k = 1, sum = 0;
            do
            {
                sum += k;
                k++;

            } while (k <= 100);

            Console.WriteLine(sum);
        }

        // For.
        {
            int sum = 0;
            for (int k = 1; k <= 100; k++)
            {
                sum += k;
            }

            Console.WriteLine(sum);
        }

        // Switch.
        {
            int k = 3;
            switch (k)
            {
                case 1:
                    Console.WriteLine("It's 1");
                    break;

                case 2:
                    Console.WriteLine("It's 2");
                    break;

                case 3:
                    Console.WriteLine("It's 3");
                    break;

                default:
                    Console.WriteLine("I'm not sure");
                    break;
            }
        }

        // Switch pass through (goto case: a case does not fall through).
        {
            int k = 1;
            int sum = 0;

            switch (k)
            {
                case 0:
                    sum++;
                    goto case 1;

                case 1:
                    sum++;
                    goto case 2;

                case 2:
                    sum++;
                    goto default;

                default:
                    sum++;
                    break;
            }

            Console.WriteLine(sum);
        }
    }
}

