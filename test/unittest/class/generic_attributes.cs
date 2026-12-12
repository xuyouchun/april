// A generic attribute: [Range<Int32>(1, 5)], the arguments of the constructor and the named ones take the types of its generic arguments. It is
// written in the assembly and read by the reflection.

/* EXPECT

type 7
field 1 5 ok
named hi 3
two 2
string x
done

*/

import System;

using System;
using System.Reflection;

class GAttribute<T> : Attribute
{
    public T Value;
    public String Note;

    public GAttribute(T value) { Value = value; }
}

class RangeAttribute<T> : Attribute
{
    public T Min;
    public T Max;

    public RangeAttribute(T min, T max) { Min = min; Max = max; }
}

[G<Int32>(7)]
class Doc
{
    [Range<Int32>(1, 5)]
    public Int32 Count;

    [G<String>("hi", Note = "n")]
    public Int32 Named;

    [G<Int32>(1)]
    [G<String>("x")]
    public Int32 Two;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Type type = Type.GetType(new Doc());

        GAttribute<Int32> doc = (GAttribute<Int32>)type.GetAttributes()[0];
        Console.WriteLine("type " + doc.Value);

        RangeAttribute<Int32> range = (RangeAttribute<Int32>)type.GetField("Count").GetAttributes()[0];
        Console.WriteLine("field " + range.Min + " " + range.Max + " " + (range.Max > range.Min? "ok" : "wrong"));

        GAttribute<String> named = (GAttribute<String>)type.GetField("Named").GetAttributes()[0];
        Console.WriteLine("named " + named.Value + " " + (named.Note == "n"? 3 : 0));

        Array<Attribute> two = type.GetField("Two").GetAttributes();
        Console.WriteLine("two " + two.Length);
        Console.WriteLine("string " + ((GAttribute<String>)two[1]).Value);

        Console.WriteLine("done");
    }
}
