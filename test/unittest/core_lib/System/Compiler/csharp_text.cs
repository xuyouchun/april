// CSharp and CodeWriter (System.Compiler.Languages): the text of C# that a language writes.

/* EXPECT

"a\"b\\c\n\t\u0001"
'\''
'x'
true
(-5)
7L
(-8L)
2.5
3.0
1E+20
System.Double.NaN
@class
name
True
False
True
False
Max(1, 2)
f()
x.y
a[1, 2]
(x => (x + 1))
((x, y) => (x + y))
((int)v)
(c ? a : b)
(1, 2, 3)
new int[] { 1, 2 }
new Foo(1)
Foo<A, B>
for (Int32 i = 0; i < n; i++)
{
    if (x)
    {
        Go();
        return;
    }
}
a
  b
  c
0

*/

import System;

using System;
using System.Compiler.Languages;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(CSharp.Literal("a\"b\\c\n\t\u0001"));
        Console.WriteLine(CSharp.Literal('\''));
        Console.WriteLine(CSharp.Literal('x'));
        Console.WriteLine(CSharp.Literal(true));
        Console.WriteLine(CSharp.Literal(-5));
        Console.WriteLine(CSharp.Literal(7L));
        Console.WriteLine(CSharp.Literal(-8L));
        Console.WriteLine(CSharp.Literal(2.5));
        Console.WriteLine(CSharp.Literal(3.0));
        Console.WriteLine(CSharp.Literal(1e20));
        Console.WriteLine(CSharp.Literal(Double.NaN));
        Console.WriteLine(CSharp.Identifier("class"));
        Console.WriteLine(CSharp.Identifier("name"));
        Console.WriteLine(CSharp.IsKeyword("while"));
        Console.WriteLine(CSharp.IsKeyword("While"));
        Console.WriteLine(CSharp.IsIdentifier("_a1"));
        Console.WriteLine(CSharp.IsIdentifier("1a"));

        Console.WriteLine(CSharp.Call("Max", "1", "2"));
        Console.WriteLine(CSharp.Call("f"));
        Console.WriteLine(CSharp.Member("x", "y"));
        Console.WriteLine(CSharp.Index("a", new String[] { "1", "2" }));
        Console.WriteLine(CSharp.Lambda(new String[] { "x" }, CSharp.Binary("x", "+", "1")));
        Console.WriteLine(CSharp.Lambda(new String[] { "x", "y" }, CSharp.Binary("x", "+", "y")));
        Console.WriteLine(CSharp.Cast("int", "v"));
        Console.WriteLine(CSharp.Conditional("c", "a", "b"));
        Console.WriteLine(CSharp.Tuple(new String[] { "1", "2", "3" }));
        Console.WriteLine(CSharp.NewArray("int", new String[] { "1", "2" }));
        Console.WriteLine(CSharp.New("Foo", new String[] { "1" }));
        Console.WriteLine(CSharp.Generic("Foo", new String[] { "A", "B" }));

        CodeWriter writer = new CodeWriter();
        writer.Open("for (Int32 i = 0; i < n; i++)");
        writer.Open("if (x)");
        writer.Line("Go();");
        writer.Line("return;");
        writer.Close();
        writer.Close();
        Console.Write(writer.ToString());

        // The lines of a text are indented one by one.
        CodeWriter other = new CodeWriter("  ");
        other.Line("a");
        other.Line("  b\n  c");
        Console.Write(other.ToString());
        Console.WriteLine(writer.Level);
    }
}
