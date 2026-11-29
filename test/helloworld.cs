import System;

using System;
using System.Collections;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;

typedef MyArray<T> = T[];
typedef MyList<T> = List<MyArray<T>>;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        try
        {
            int a[10][2];

            Console.WriteLine($"Hello, World! - {a.GetType()}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
 }

