import System;

using System;
using System.Collections;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;
using System.Utilities;

typedef MyArray<T> = T[];
typedef MyList<T> = List<MyArray<T>>;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        try
        {
            string arr[10] = { "Hello", "World" };

            Console.WriteLine($"Hello, World! - {arr.GetType()}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
 }

