// AttributeUsage(validOn, AllowMultiple, Inherited): where an attribute can be put, whether it can be repeated. What is allowed is compiled and read
// by the reflection; the attribute class can be written after its use, and the usage of a base class is the one of the classes that derive from it.

/* EXPECT

type 2 5 a
method 1
field 1
base 1
usage 4 True False
inherit 1 0 1
done

*/

import System;

using System;
using System.Reflection;

[Tag(1)]
[Tag(5)]
class Doc
{
    [Once]
    public void Run() { }

    [Once]
    public Int32 Field;
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
class TagAttribute : Attribute
{
    public Int32 Value;
    public TagAttribute(Int32 value) { Value = value; }
}

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Field)]
class OnceAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
class BaseAttribute : Attribute { }

class DerivedAttribute : BaseAttribute { }

class Other
{
    [Derived]
    public void Go() { }
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
class Declared : Attribute { }

[AttributeUsage(AttributeTargets.Class)]
class KeptAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
class OwnAttribute : Attribute { }

[Kept, Own]
class Parent { }

[Kept]
class Child : Parent { }

class GrandChild : Child { }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Type type = Type.GetType(new Doc());
        Array<Attribute> tags = type.GetAttributes();
        Console.WriteLine("type " + tags.Length + " " + ((TagAttribute)tags[1]).Value + " a");
        Console.WriteLine("method " + type.GetMethod("Run", new Type[0]).GetAttributes().Length);
        Console.WriteLine("field " + type.GetField("Field").GetAttributes().Length);
        Console.WriteLine("base " + Type.GetType(new Other()).GetMethod("Go", new Type[0]).GetAttributes().Length);

        AttributeUsageAttribute usage = (AttributeUsageAttribute)Type.GetType(new Declared()).GetAttributes()[0];
        Console.WriteLine("usage " + (Int32)usage.ValidOn + " " + usage.AllowMultiple + " " + usage.Inherited);
        // The attributes of the base types are taken when they are inherited (Inherited = false: not): a Kept that the type has is not repeated.
        Type kept = Type.GetType(new KeptAttribute());
        Type own = Type.GetType(new OwnAttribute());
        Console.WriteLine("inherit " + Type.GetType(new GrandChild()).GetAttributes(kept, true).Length + " "
                          + Type.GetType(new GrandChild()).GetAttributes(own, true).Length + " "
                          + Type.GetType(new Parent()).GetAttributes(own, true).Length);
        Console.WriteLine("done");
    }
}
