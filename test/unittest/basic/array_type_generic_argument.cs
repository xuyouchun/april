// An array type as a generic argument, a nested array and a nullable array: the type of an array is the public rule $array_type,
// and its left cycle (array_type -> cs_array_type_name -> type_name -> array_type) consumes the '[': it is not a dead cycle
// (a regression made `new List<Int32[]>()` a parse error that never ended).

/* EXPECT

2
3
2
1

*/

import System;

using System;
using System.Collections;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        List<Int32[]> list = new List<Int32[]>();
        list.Add(new Int32[] { 1, 2 });
        list.Add(new Int32[] { 3 });
        Console.WriteLine(list[0].Length);

        Int32[][] jag = new Int32[2][];
        jag[0] = new Int32[3];
        jag[1] = new Int32[1];
        Console.WriteLine(jag[0].Length);

        Dictionary<String, Int32[]> map = new Dictionary<String, Int32[]>();
        map["a"] = new Int32[2];
        Console.WriteLine(map["a"].Length);
        Console.WriteLine(list[1].Length);
    }
}
