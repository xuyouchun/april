// cs is before vb: `Integer` is a name for cs, the first language of the file.
using System;
using language cs;
using language vb;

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
