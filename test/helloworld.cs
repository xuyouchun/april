import System; using language literals;

using System;
using System.Collections;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;
// using System.Utilities;

typedef MyArray<T> = T[];
typedef MyList<T> = List<MyArray<T>>;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        try
        {
            typedef Int = System.Numerics.Int<360>;
            Int a = 10, b = 20;
            Int c = a + b;

            Console.WriteLine($"The sum of {a} and {b} is {c}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
 }

