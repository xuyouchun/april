// Attributes: a param of the constructor can have a default value ([Prop] leaves it out), and a field, a property or a param can be of a
// nullable reference type (String?, Object?): the value that is written reaches it, null too.

/* EXPECT

A hi L 5 t 3
B null null null null 0
C null null x null 0
done

*/

import System;

using System;
using System.Reflection;

enum Mode { Auto, Yes, No }

class PropAttribute : Attribute
{
    public String? Category;
    public Object? Default;
    public String? Text { get; set; }
    public Mode ReadOnly;
    public String? Description;
    public Int32 Extra;

    public PropAttribute(String? description = null, Int32 extra = 0)
    {
        Description = description;
        Extra = extra;
    }
}

class W
{
    [Prop("hi", 3, Category = "L", Default = 5, Text = "t")]
    public Int32 A;

    [Prop]
    public Int32 B;

    [Prop(null, Default = "x")]
    public Int32 C;
}

class Program
{
    static String Show(Object? value) => value == null? "null" : "" + value;

    [EntryPoint]
    public static void Main()
    {
        foreach (String n in new String[] { "A", "B", "C" })
        {
            PropAttribute p = (PropAttribute)Type.GetType(new W()).GetField(n).GetAttributes()[0];
            Console.WriteLine(n + " " + Show(p.Description) + " " + Show(p.Category) + " " + Show(p.Default) + " " + Show(p.Text) + " " + p.Extra);
        }

        Console.WriteLine("done");
    }
}
