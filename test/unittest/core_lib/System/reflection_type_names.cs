// The full name of a type has the name of its assembly when it is a library (System.Int32, System.Text.StringBuilder); the types of a program have none. Type.GetType(String)
// finds a type by "Type, Assembly", by "Assembly.Name" (the assembly is the part before a dot, the longest first), by the full name of a type of the program, or by a name of
// System. Assembly.GetLoaded and Assembly.Find list the assemblies of the program.

/* EXPECT

full System.Int32 Plain Shapes.Circle System.Text.StringBuilder
inside Int32 Text.StringBuilder Plain
by-full True True True
by-comma True True False
by-short True True True
program True True
missing True True
throws True
loaded True True System True
tables True 1 True
generic True

*/

import System;

using System;
using System.Reflection;
using System.Text;

class Plain { }

namespace Shapes
{
    class Circle { }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("full " + typeof(Int32).FullName + " " + typeof(Plain).FullName + " " + typeof(Shapes.Circle).FullName + " " + typeof(StringBuilder).FullName);
        Console.WriteLine("inside " + typeof(Int32).NameInAssembly + " " + typeof(StringBuilder).NameInAssembly + " " + typeof(Plain).NameInAssembly);

        Console.WriteLine("by-full " + (Type.GetType("System.Int32") == typeof(Int32)) + " " + (Type.GetType("System.Text.StringBuilder") == typeof(StringBuilder)) + " "
                          + (Type.GetType("System.String") == typeof(String)));
        Console.WriteLine("by-comma " + (Type.GetType("Text.StringBuilder, System") == typeof(StringBuilder)) + " " + (Type.GetType("System.Text.StringBuilder, System") == typeof(StringBuilder))
                          + " " + (Type.GetType("StringBuilder, System") != null));
        Console.WriteLine("by-short " + (Type.GetType("Int32") == typeof(Int32)) + " " + (Type.GetType("Text.StringBuilder") == typeof(StringBuilder)) + " "
                          + (Type.GetType(" String ") == typeof(String)));
        Console.WriteLine("program " + (Type.GetType("Plain") == typeof(Plain)) + " " + (Type.GetType("Shapes.Circle") == typeof(Shapes.Circle)));
        Console.WriteLine("missing " + (Type.GetType("Nothing") == null) + " " + (Type.GetType("System.Nothing") == null));

        bool thrown = false;
        try
        {
            Type.GetType("Nothing", true);
        }
        catch (ArgumentException)
        {
            thrown = true;
        }

        Console.WriteLine("throws " + thrown);

        Array<Assembly> loaded = Assembly.GetLoaded();
        Assembly? core = Assembly.Find("System");
        Console.WriteLine("loaded " + (loaded.Length >= 2) + " " + (core != null) + " " + core!.Name + " " + (Assembly.Find("Nothing") == null));
        Console.WriteLine("tables " + (core.GetTypes().Length > 100) + " " + (typeof(Plain).Assembly!.GetType("Plain") == typeof(Plain) ? 1 : 0) + " " + (core.GetType("Int32") == typeof(Int32)));
        Console.WriteLine("generic " + (Type.GetType("System.Collections.List<Int32>") == null));
    }
}
