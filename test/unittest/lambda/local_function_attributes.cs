// Attributes of a local function: they are the attributes of the method of its lambda, they are written before the function like the ones of
// a method.

/* EXPECT

log a
run 25
tag square 2
tag plain 1

*/

import System;
using System;
using System.Reflection;

class TagAttribute : Attribute
{
    public String Name;
    public Int32 Level;
    public TagAttribute(String name, Int32 level) { Name = name; Level = level; }
}

class Program
{
    static Int32 Run(Int32 k)
    {
        [Tag("square", 2)]
        Int32 Square(Int32 x) => x * x;

        [Tag("plain", 1)]
        void Log(String m) { Console.WriteLine("log " + m); }

        Log("a");
        return Square(k);
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("run " + Run(5));
        foreach (Method m in typeof(Program).GetMethods())
        {
            Array<Attribute> attrs = m.GetAttributes();
            foreach (Attribute a in attrs)
            {
                if (Type.GetType(a).FullName == "TagAttribute")
                {
                    TagAttribute t = (TagAttribute)a;
                    Console.WriteLine("tag " + t.Name + " " + t.Level);
                }
            }
        }
    }
}
