// Arrays by reflection: Type.IsArray, GetElementType, Array.CreateInstance(Type, Int32), GetValue and SetValue (numbers, strings, objects).

/* EXPECT

True System.Int32 False System.String
3 5 0 7 7
2 True a a
2 True 9 9

*/

import System;

using System;
using System.Reflection;

class Item { public Int32 V; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Type ti = typeof(Int32[]);
        Console.WriteLine(ti.IsArray + " " + ti.GetElementType().FullName + " " + typeof(Int32).IsArray + " " + typeof(String[]).GetElementType().FullName);

        Array ints = Array.CreateInstance(typeof(Int32[]), 3);
        ints.SetValue(5, 0);
        ints.SetValue(7, 2);
        Int32[] ia = (Int32[])ints;
        Console.WriteLine(ia.Length + " " + ia[0] + " " + ia[1] + " " + ia[2] + " " + ints.GetValue(2));

        Array strs = Array.CreateInstance(typeof(String[]), 2);
        strs.SetValue("a", 1);
        String[] sa = (String[])strs;
        Console.WriteLine(sa.Length + " " + (sa[0] == null) + " " + sa[1] + " " + strs.GetValue(1));

        Array items = Array.CreateInstance(typeof(Item[]), 2);
        Item it = new Item();
        it.V = 9;
        items.SetValue(it, 1);
        Item[] ta = (Item[])items;
        Console.WriteLine(ta.Length + " " + (ta[0] == null) + " " + ta[1].V + " " + ((Item)items.GetValue(1)).V);
    }
}
