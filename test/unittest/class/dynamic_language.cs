// The language dynamic: the type `dynamic` is System.Dynamic. The members, the calls, the operators and the indexers of a dynamic value are found when the
// program runs; a dynamic value is converted to any type by an assignment, an initial value, a return and a cast. Console.WriteLine(d) takes the Object overload.

/* EXPECT

expando abc 4
object 5
call 13
convert 10
class 5
return 10
cast 4
arith 8
double 12.5
compare True
string x15
concat xb
index 20
array 3
nested 7
tostring p7
write 11
compound 13
print System.Runtime.Dynamic.ExpandoObject
missing member
missing method
bad convert

*/

import System;

using System;
using System.Collections;
using System.Runtime.Dynamic;
using language dynamic;
using language csharp;

public class Foo
{
    public Int32 X = 5;

    public Int32 Add(Int32 a, Int32 b) { return a + b + X; }

    public String Name { get { return "p" + X; } }

    public Foo Next;

    public Int32 this[Int32 i] { get { return i * 10; } }
}

public class Program
{
    static Int32 Ret(dynamic d) { return d; }

    [EntryPoint]
    public static void Main()
    {
        // An expando object: the members are made by writing them.
        dynamic e = new ExpandoObject();
        e.Name = "abc";
        e.Count = 1;
        e.Count += 2;
        e.Count++;
        Console.WriteLine("expando " + e.Name + " " + e.Count);

        // The members and the methods of an object.
        dynamic f = new Foo();
        Console.WriteLine("object " + f.X);
        Console.WriteLine("call " + f.Add(1, 7));

        // The conversions.
        Int32 n = f.X + 5;
        Console.WriteLine("convert " + n);
        Foo g = f;
        Console.WriteLine("class " + g.X);
        Console.WriteLine("return " + Ret(f.X + 5));
        Console.WriteLine("cast " + (Int32)e.Count);

        // The operators.
        dynamic a = 3;
        dynamic b = 5;
        Console.WriteLine("arith " + (a + b));
        dynamic x = 2.5;
        Console.WriteLine("double " + (x * b));
        Console.WriteLine("compare " + (a < b));
        dynamic s = "x";
        Console.WriteLine("string " + (s + (a + 12)));
        Console.WriteLine("concat " + (s + "b"));

        // The indexers.
        Console.WriteLine("index " + f[2]);
        dynamic arr = new Int32[] { 1, 2, 3 };
        Console.WriteLine("array " + arr[2]);

        // A member of a member.
        Foo next = new Foo();
        next.X = 7;
        f.Next = next;
        Console.WriteLine("nested " + f.Next.X);
        Console.WriteLine("tostring " + next.Name);

        // Writing.
        f.X = 10;
        f.X++;
        Console.WriteLine("write " + f.X);
        f.X += 2;
        Console.WriteLine("compound " + f.X);

        Console.WriteLine("print " + e.Value);

        // The errors of the binder are exceptions of the program.
        try { Console.WriteLine(f.Missing); }
        catch (RuntimeBinderException) { Console.WriteLine("missing member"); }

        try { f.Nothing(1); }
        catch (RuntimeBinderException) { Console.WriteLine("missing method"); }

        try { String bad = f.X; }
        catch (Exception) { Console.WriteLine("bad convert"); }
    }
}
