// A Char is an UInt16 for the virtual machine (it has no xil type of its own): its operators still follow the type Char.
// Char versus UInt16 stay different types for the compiler, in arithmetic, comparison, conversions, arrays, fields, pointers.

/* EXPECT

b 98 True
True False True
65 97 65535 0
abc 3
x 120
a b c
True True
65 97
c 1

*/

import System;

using System;

class Holder
{
    public Char Value = 'q';
    public UInt16 Number = 65;
    public static Char Shared = 'k';
}

class Program
{
    static Char Echo(Char c) { return c; }

    static UInt16 EchoNumber(UInt16 n) { return n; }

    [EntryPoint]
    public static void Main()
    {
        // The arithmetic of a Char is a Char; the one of an UInt16 is an Int32.
        Char c = 'a';
        Char d = c + 1;
        UInt16 n = 97;
        Int32 m = n + 1;
        Console.WriteLine(d + " " + m.ToString().Length * 49 + " " + (d == 'b'));

        // Compare a Char with a Char, with a number, with an UInt16.
        UInt16 u = 98;
        Console.WriteLine((c < d) + " " + (c == 98) + " " + (d == u));

        // Conversions between Char and numbers wrap at 16 bits.
        Int32 big = 65537 + 64;
        Char w = (Char)big;
        UInt16 back = (UInt16)w;
        Char m1 = (Char)(-1);
        Char z = (Char)65536;
        Console.WriteLine((Int32)w + " " + (Int32)'a' + " " + (Int32)m1 + " " + (Int32)z);

        // Strings, indexes and arrays of Chars.
        String s = "abc";
        Char[] arr = new Char[3];
        Console.Write(s + " ");
        for (Int32 i = 0; i < 3; i++)
            arr[i] = s[i];
        Console.WriteLine(arr.Length);

        arr[0] = 'x';
        Console.WriteLine(arr[0] + " " + (Int32)arr[0]);
        UInt16[] nums = new UInt16[3];
        nums[1] = 97;
        Console.WriteLine((Char)(nums[1]) + " " + (Char)(nums[1] + 1) + " " + (Char)(nums[1] + 2));

        // Fields and methods of Char and UInt16.
        Holder h = new Holder();
        Console.WriteLine((h.Value == 'q') + " " + (Holder.Shared == 'k'));
        Console.WriteLine(EchoNumber(h.Number) + " " + (Int32)Echo('a'));

        // ++ -- and compound assignments.
        Char e = 'b';
        e++;
        Char[] cs = new Char[1];
        cs[0] = 'b';
        cs[0]++;
        Console.WriteLine(e + " " + (Int32)(cs[0] - 'b'));
    }
}
