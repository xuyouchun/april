// A Type (and a Method, a Field ...) is an object of the class of the reflection: it can be an Object, be tested (is, as, a cast), be the
// key of a Dictionary or a HashSet, and have a text.

/* EXPECT

True True False
System.Int32 Int32
System.Reflection.Type System.Int32
2 True
True 1
True False ToString
True

*/

import System;

using System;
using System.Utilities;
using System.Collections;
using System.Reflection;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Object o = typeof(Int32);
        Console.WriteLine((o is Type) + " " + (o as Type != null) + " " + (o is Method));
        Console.WriteLine(o + " " + ((Type)o).Name);
        Console.WriteLine(o.GetType() + " " + ((Type)o).FullName);

        Dictionary<Type, Int32> d = new Dictionary<Type, Int32>();
        d[typeof(Int32)] = 1;
        d[typeof(String)] = 2;
        Console.WriteLine(d[typeof(String)] + " " + d.ContainsKey(typeof(Int32)));

        HashSet<Type> h = new HashSet<Type>();
        h.Add(typeof(Int32));
        h.Add(typeof(Int32));
        Console.WriteLine(h.Contains(typeof(Int32)) + " " + h.Count);

        Method m = typeof(String).GetMethod("ToString", new Type[0]);
        Object p = m;
        Console.WriteLine((p is Method) + " " + (p is Type) + " " + p);

        Object[] items = new Object[] { typeof(Int32), m };
        Console.WriteLine(items[0] == (Object)typeof(Int32));
    }
}
