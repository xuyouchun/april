// The compiler marks the assembly of a class that has LanguageAttribute with LanguageClassAttribute (the full name of the class).

/* EXPECT

marks: 2
Calc
Words.Upper
found: 2 2
0: Calc calc  [root]
1: Words.Upper upper up <info><author>ann</author></info>
again: 0
problem: null
problem: null
problem: the name 'abcdefghijklmnopq' is longer than 16 characters
problem: the name 'Calc' has a character that is not a lowercase letter
problem: the alias 'abcdefghi' is longer than 8 characters
problem: the alias '1a' must be lowercase letters and digits, and start with a letter
problem: null

*/

import System;

using System;
using System.Compiler.Languages;
using System.Reflection;

[Language("calc", Info = "[root]")]
class Calc : Language
{
    public override String GetPattern() => "";

    public override String Translate(ParseTree tree, LanguageContext context) => "";
}

namespace Words
{
    [Language("upper", Aliases = "up", Info = "<info><author>ann</author></info>")]
    class Upper : Language
    {
        public override String GetPattern() => "";

        public override String Translate(ParseTree tree, LanguageContext context) => "";
    }
}

class NotALanguage
{
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Array<Attribute> marks = typeof(Program).Assembly.GetAttributes(typeof(LanguageClassAttribute));
        Console.WriteLine("marks: " + marks.Length);

        for (Int32 k = 0; k < marks.Length; k++)
            Console.WriteLine(((LanguageClassAttribute)marks[k]).Class.FullName);

        Int32 found = LanguageHost.Discover(typeof(Program).Assembly);
        Console.WriteLine("found: " + found + " " + LanguageHost.Count());
        for (Int32 k = 0; k < LanguageHost.Count(); k++)
        {
            Console.WriteLine(k + ": " + LanguageHost.ClassNameOf(k) + " " + LanguageHost.NameOf(k) + " "
                              + LanguageHost.AliasesOf(k) + " " + LanguageHost.InfoOf(k));
        }

        Console.WriteLine("again: " + LanguageHost.Discover(typeof(Program).Assembly));

        Console.WriteLine("problem: " + (LanguageNames.Check("calc", "cc, c1") ?? "null"));
        Console.WriteLine("problem: " + (LanguageNames.Check("", null) ?? "null"));
        Console.WriteLine("problem: " + LanguageNames.Check("abcdefghijklmnopq", null));
        Console.WriteLine("problem: " + LanguageNames.Check("Calc", null));
        Console.WriteLine("problem: " + LanguageNames.Check("calc", "abcdefghi"));
        Console.WriteLine("problem: " + LanguageNames.Check("calc", "ok 1a"));
        Console.WriteLine("problem: " + (LanguageNames.Check("abcdefghijklmnop", "abcdefgh") ?? "null"));
    }
}
