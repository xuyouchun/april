// [BitField(field, shift, width)]: a property that is some bits of a field.

/* EXPECT

5 -3 True 493
1 -3 489
-15 393

*/

using System;
using System.Runtime.InteropServices;

struct Flags
{
    public UInt32 bits;
    [BitField("bits", 0, 3)] public UInt32 Mode { get; set; }
    [BitField("bits", 3, 5)] public Int32 Delta { get; set; }
    [BitField("bits", 8, 1)] public Boolean On { get; set; }
}

class P
{
    static void Main()
    {
        Flags f = new Flags();
        f.Mode = 5; f.Delta = -3; f.On = true;
        Console.WriteLine(f.Mode + " " + f.Delta + " " + f.On + " " + f.bits);
        f.Mode = 9;
        Console.WriteLine(f.Mode + " " + f.Delta + " " + f.bits);
        f.Delta += 20;
        Console.WriteLine(f.Delta + " " + f.bits);
    }
}
