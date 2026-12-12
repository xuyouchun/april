// CallerMemberName, CallerFilePath, CallerLineNumber: a param that has one takes, when the call does not give its argument, the member that calls,
// the file or the line of the call. An argument that is given is kept, a param that a named argument skips takes the value too.

/* EXPECT

first|Run|48
explicit|me|5
7|Run|9
1|Run|9
7|Run|3
ctor t|Run
main|Main|60
True
*/

import System;

using System;
using System.Runtime.CompilerServices;

class Logger
{
    public static String Last = "";

    public static void Log(String text, [CallerMemberName] String member = "", [CallerLineNumber] Int32 line = 0)
    {
        Last = text + "|" + member + "|" + line;
        Console.WriteLine(Last);
    }

    public static String Where([CallerFilePath] String path = "") => path;

    public static void Mixed(Int32 a = 7, [CallerMemberName] String member = "", Int32 b = 9)
    {
        Console.WriteLine(a + "|" + member + "|" + b);
    }

    public Logger(String tag, [CallerMemberName] String member = "")
    {
        Console.WriteLine("ctor " + tag + "|" + member);
    }
}

class Program
{
    static void Run()
    {
        Logger.Log("first");
        Logger.Log("explicit", "me", 5);
        Logger.Mixed();
        Logger.Mixed(1);
        Logger.Mixed(b: 3);
        new Logger("t");
    }

    [EntryPoint]
    public static void Main()
    {
        Run();
        Logger.Log("main");
        Console.WriteLine(Logger.Where().EndsWith("caller_attributes.cs"));
    }
}
