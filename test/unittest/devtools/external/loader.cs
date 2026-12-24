// Loads the languages that libraries tell the IDE of (ExternalLanguages): args are the files given to `april lang list`.

import System;
import April.DevTools.Languages;
import April.DevTools.Processes;

using System;
using April.DevTools.Languages;
using April.DevTools.Processes;

class Program
{
    [EntryPoint]
    public static void Main(String[] args)
    {
        String files = "";
        for (Int32 i = 0; i < args.Length; i++)
            files += " " + args[i];

        Console.WriteLine("before " + (Languages.ForExtension(".demo") == null));
        Console.WriteLine("loaded " + ExternalLanguages.Load(files));
        LanguageSupport? demo = Languages.ForExtension(".demo");
        Console.WriteLine(demo == null? "none" : demo.Name + " " + demo.IsKeyword("foo") + " " + demo.IsKeyword("zzz"));
        Console.WriteLine(Languages.ForPath("a/b.demo").Name);
    }
}
