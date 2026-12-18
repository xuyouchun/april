// The search of the members by name uses the indexes of the runtime for a type that has many members: the results are the
// same as those of a type that has few, and do not change when the search is repeated (the index is built at the third one).

/* EXPECT

field F7 F7
field none True
property P11 P11
property none True
method M20 M20 1
method Pick 3
pick-0 Pick 0
pick-1 Pick 1
pick-2 Pick 2
method none 0
default ctor Wide 0
no default True
small default 0
small M1 M1
again 4 M20 3 Pick True
make Wide 5

*/

import System;

using System;
using System.Reflection;

class Wide
{
    public Int32 F0;
    public Int32 F1;
    public Int32 F2;
    public Int32 F3;
    public Int32 F4;
    public Int32 F5;
    public Int32 F6;
    public Int32 F7;
    public Int32 F8;
    public Int32 F9;
    public Int32 F10;
    public Int32 F11;
    public Int32 F12;
    public Int32 F13;
    public Int32 F14;
    public Int32 P0 { get { return 0; } }
    public Int32 P1 { get { return 1; } }
    public Int32 P2 { get { return 2; } }
    public Int32 P3 { get { return 3; } }
    public Int32 P4 { get { return 4; } }
    public Int32 P5 { get { return 5; } }
    public Int32 P6 { get { return 6; } }
    public Int32 P7 { get { return 7; } }
    public Int32 P8 { get { return 8; } }
    public Int32 P9 { get { return 9; } }
    public Int32 P10 { get { return 10; } }
    public Int32 P11 { get { return 11; } }
    public Int32 M0(Int32 a) { return a + 0; }
    public Int32 M1(Int32 a) { return a + 1; }
    public Int32 M2(Int32 a) { return a + 2; }
    public Int32 M3(Int32 a) { return a + 3; }
    public Int32 M4(Int32 a) { return a + 4; }
    public Int32 M5(Int32 a) { return a + 5; }
    public Int32 M6(Int32 a) { return a + 6; }
    public Int32 M7(Int32 a) { return a + 7; }
    public Int32 M8(Int32 a) { return a + 8; }
    public Int32 M9(Int32 a) { return a + 9; }
    public Int32 M10(Int32 a) { return a + 10; }
    public Int32 M11(Int32 a) { return a + 11; }
    public Int32 M12(Int32 a) { return a + 12; }
    public Int32 M13(Int32 a) { return a + 13; }
    public Int32 M14(Int32 a) { return a + 14; }
    public Int32 M15(Int32 a) { return a + 15; }
    public Int32 M16(Int32 a) { return a + 16; }
    public Int32 M17(Int32 a) { return a + 17; }
    public Int32 M18(Int32 a) { return a + 18; }
    public Int32 M19(Int32 a) { return a + 19; }
    public Int32 M20(Int32 a) { return a + 20; }
    public Int32 M21(Int32 a) { return a + 21; }
    public Int32 M22(Int32 a) { return a + 22; }
    public Int32 M23(Int32 a) { return a + 23; }
    public Int32 M24(Int32 a) { return a + 24; }
    public Int32 M25(Int32 a) { return a + 25; }
    public Int32 M26(Int32 a) { return a + 26; }
    public Int32 M27(Int32 a) { return a + 27; }
    public Int32 M28(Int32 a) { return a + 28; }
    public Int32 M29(Int32 a) { return a + 29; }
    public Int32 Pick() { return 0; }
    public Int32 Pick(Int32 a) { return 1; }
    public Int32 Pick(Int32 a, Int32 b) { return 2; }

    public Int32 Mark = 5;
    public Wide() { }
}

class NoDefault
{
    public Int32 M0(Int32 a) { return a + 0; }
    public Int32 M1(Int32 a) { return a + 1; }
    public Int32 M2(Int32 a) { return a + 2; }
    public Int32 M3(Int32 a) { return a + 3; }
    public Int32 M4(Int32 a) { return a + 4; }
    public Int32 M5(Int32 a) { return a + 5; }
    public Int32 M6(Int32 a) { return a + 6; }
    public Int32 M7(Int32 a) { return a + 7; }
    public Int32 M8(Int32 a) { return a + 8; }
    public Int32 M9(Int32 a) { return a + 9; }
    public Int32 M10(Int32 a) { return a + 10; }
    public Int32 M11(Int32 a) { return a + 11; }
    public Int32 M12(Int32 a) { return a + 12; }
    public Int32 M13(Int32 a) { return a + 13; }
    public Int32 M14(Int32 a) { return a + 14; }
    public Int32 M15(Int32 a) { return a + 15; }
    public Int32 M16(Int32 a) { return a + 16; }
    public Int32 M17(Int32 a) { return a + 17; }
    public Int32 M18(Int32 a) { return a + 18; }
    public Int32 M19(Int32 a) { return a + 19; }
    public Int32 M20(Int32 a) { return a + 20; }
    public Int32 M21(Int32 a) { return a + 21; }
    public Int32 M22(Int32 a) { return a + 22; }
    public Int32 M23(Int32 a) { return a + 23; }
    public Int32 M24(Int32 a) { return a + 24; }
    public Int32 M25(Int32 a) { return a + 25; }
    public Int32 M26(Int32 a) { return a + 26; }
    public Int32 M27(Int32 a) { return a + 27; }
    public Int32 M28(Int32 a) { return a + 28; }
    public Int32 M29(Int32 a) { return a + 29; }
    public NoDefault(Int32 x) { }
}

class Small
{
    public Int32 M1() { return 1; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Type wide = typeof(Wide);

        for (Int32 round = 0; round < 5; round++)
        {
            Field? f = wide.GetField("F7");
            Property? p = wide.GetProperty("P11");
            Array<Method> m = wide.GetMethods("M20");
            Array<Method> pick = wide.GetMethods("Pick");

            if (round == 0)
            {
                Console.WriteLine("field F7 " + f!.Name);
                Console.WriteLine("field none " + (wide.GetField("Nope") == null));
                Console.WriteLine("property P11 " + p!.Name);
                Console.WriteLine("property none " + (wide.GetProperty("Nope") == null));
                Console.WriteLine("method M20 " + m[0].Name + " " + m.Length);
                Console.WriteLine("method Pick " + pick.Length);

                for (Int32 k = 0; k < pick.Length; k++)
                    Console.WriteLine("pick-" + k + " " + pick[k].Name + " " + pick[k].GetParameters().Length);

                Console.WriteLine("method none " + wide.GetMethods("Nope").Length);

                Method? ctor = wide.GetDefaultConstructor();
                Console.WriteLine("default ctor " + ctor!.DeclaringType.FullName + " " + ctor.GetParameters().Length);
                Console.WriteLine("no default " + (typeof(NoDefault).GetDefaultConstructor() == null));

                Method? small = typeof(Small).GetDefaultConstructor();
                Console.WriteLine("small default " + small!.GetParameters().Length);
                Console.WriteLine("small M1 " + typeof(Small).GetMethods("M1")[0].Name);
            }
            else if (round == 4)
            {
                Console.WriteLine("again " + round + " " + m[0].Name + " " + pick.Length + " Pick " + (wide.GetDefaultConstructor() != null));
            }
        }

        Wide made = Activator.CreateInstance<Wide>();
        Console.WriteLine("make Wide " + made.Mark);
    }
}
