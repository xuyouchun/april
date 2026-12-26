// EXPECT
// 13
using System;
using language vb;
using language cs;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // The declarations of both languages in one file: the types of vb (Integer) are names of the shared $type_name.
        Int32 x = 3;
        Integer a = 10;
        Console.WriteLine(x + a);
    }
}
