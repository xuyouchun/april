import System;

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
            Tuple<int, int> myTuple = new Tuple<int, int>(5, 10);
            Console.WriteLine(myTuple.Item1); // Output: 5
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
 }

