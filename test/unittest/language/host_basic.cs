// The methods that the compiler calls to use a language written in April (LanguageHost): making it, the pattern, the lexicon, the errors.

/* EXPECT

pattern: root = expr ;
lexicon: base csharp
lexicon: base calc
aliases: lq
info: <info/>
True
error: the class Program is not derived from Language
True
error: the class Bad has no constructor without parameters
True
error: the class Compiler.Languages.Language cannot be a language: it is not a class that can be made
True
error: the block is not a tree of a language
0:0
done

*/

import System;

using System;
using System.Compiler.Languages;
using System.Reflection;
using System.Runtime.InteropServices;

[Language("calc", Aliases = "lq", Info = "<info/>")]
class Calc : Language
{
    public override String GetPattern() => "root = expr ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "1";
}

class Other : Language
{
    public override String GetPattern() => "x";

    public override String GetLexicon() => "base calc";

    public override String Translate(ParseTree tree, LanguageContext context) => throw new LanguageException("boom");
}

class Bad : Language
{
    public Bad(Int32 value) { }

    public override String GetPattern() => "x";

    public override String Translate(ParseTree tree, LanguageContext context) => "";
}

class Program
{
    static void Error()
    {
        Console.WriteLine("error: " + LanguageHost.TakeError());
    }

    [EntryPoint]
    public static void Main()
    {
        Language? calc = LanguageHost.Create(typeof(Calc));
        Console.WriteLine("pattern: " + LanguageHost.GetPattern(calc));
        Console.WriteLine("lexicon: " + LanguageHost.GetLexicon(calc));

        Language? other = LanguageHost.Create(typeof(Other));
        Console.WriteLine("lexicon: " + LanguageHost.GetLexicon(other));

        // The attribute of the class.
        Array<Attribute> attributes = typeof(Calc).GetAttributes(typeof(LanguageAttribute));
        LanguageAttribute attribute = (LanguageAttribute)attributes[0];
        Console.WriteLine("aliases: " + attribute.Aliases);
        Console.WriteLine("info: " + attribute.Info);

        // Classes that cannot be languages.
        Console.WriteLine(LanguageHost.Create(typeof(Program)) == null);
        Error();
        Console.WriteLine(LanguageHost.Create(typeof(Bad)) == null);
        Error();
        Console.WriteLine(LanguageHost.Create(typeof(Language)) == null);
        Error();

        // A memory that is not a tree.
        Ptr memory = Marshal.AllocHGlobal(64);
        for (Int32 k = 0; k < 16; k++)
            Marshal.WriteInt32(memory, k * 4, 0);

        Console.WriteLine(LanguageHost.Translate(calc, memory, 64) == null);
        Error();
        Console.WriteLine(LanguageHost.ErrorLine() + ":" + LanguageHost.ErrorColumn());

        Console.WriteLine("done");
    }
}
