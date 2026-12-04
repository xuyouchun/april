// [StructLayout] and [FieldOffset]: the fields of a struct are in the places that a compiler of C gives them (the memory is read with Marshal).

/* EXPECT

8 1 16909060
24 1 2 3 4
7 1 2 3
14 1 2 3
16 1432778632 9 1432778632
24 1 2 3 4 1.5
16
12 1 2 3 4
16 1 4096

*/

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
struct Pair
{
    public Int8 A;
    public Int32 B;
}

[StructLayout(LayoutKind.Sequential)]
struct Mixed
{
    public Int8 A;
    public Int64 B;
    public Int16 C;
    public Int8 D;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
struct Packed
{
    public Int8 A;
    public Int32 B;
    public Int16 C;
}

[StructLayout(LayoutKind.Sequential, Pack = 2)]
struct Pack2
{
    public Int8 A;
    public Int32 B;
    public Int64 C;
}

[StructLayout(LayoutKind.Explicit, Size = 16)]
struct Union
{
    [FieldOffset(0)] public Int64 L;
    [FieldOffset(0)] public Int32 I;
    [FieldOffset(8)] public Int8 Tag;
}

[StructLayout(LayoutKind.Sequential)]
struct Inner
{
    public Int8 X;
    public Int32 Y;
}

[StructLayout(LayoutKind.Sequential)]
struct Outer
{
    public Int8 A;
    public Inner I;
    public Int8 Z;
    public Double D;
}

[StructLayout(LayoutKind.Sequential)]
struct Floats
{
    public Single F;
    public Double D;
}

[StructLayout(LayoutKind.Sequential)]
struct WithBuf
{
    public Int8 Tag;
    public Int16 Buf[3];
    public Int32 N;
}

[StructLayout(LayoutKind.Sequential)]
struct WithPtr
{
    public Int8 Tag;
    public Ptr P;
}

class Program
{
    // A zeroed memory of 64 bytes.
    static Ptr Memory()
    {
        Ptr m = Marshal.AllocHGlobal(64);
        for (Int32 i = 0; i < 64; i++)
            Marshal.WriteByte(m, i, 0);

        return m;
    }

    [EntryPoint]
    public static void Main()
    {
        {
            Ptr m = Memory();
            Pair v = new Pair();
            v.A = 1;
            v.B = 0x01020304;
            m.As<Pair>().Value = v;
            Console.WriteLine(Marshal.SizeOf<Pair>() + " " + Marshal.ReadByte(m, 0) + " " + Marshal.ReadInt32(m, 4));
        }

        {
            Ptr m = Memory();
            Mixed v = new Mixed();
            v.A = 1; v.B = 2; v.C = 3; v.D = 4;
            m.As<Mixed>().Value = v;
            Console.WriteLine(Marshal.SizeOf<Mixed>() + " " + Marshal.ReadByte(m, 0) + " " + Marshal.ReadInt64(m, 8)
                + " " + Marshal.ReadInt16(m, 16) + " " + Marshal.ReadByte(m, 18));
        }

        {
            Ptr m = Memory();
            Packed v = new Packed();
            v.A = 1; v.B = 2; v.C = 3;
            m.As<Packed>().Value = v;
            Console.WriteLine(Marshal.SizeOf<Packed>() + " " + Marshal.ReadByte(m, 0) + " " + Marshal.ReadInt32(m, 1)
                + " " + Marshal.ReadInt16(m, 5));
        }

        {
            Ptr m = Memory();
            Pack2 v = new Pack2();
            v.A = 1; v.B = 2; v.C = 3;
            m.As<Pack2>().Value = v;
            Console.WriteLine(Marshal.SizeOf<Pack2>() + " " + Marshal.ReadByte(m, 0) + " " + Marshal.ReadInt32(m, 2)
                + " " + Marshal.ReadInt64(m, 6));
        }

        {
            Ptr m = Memory();
            Union v = new Union();
            v.L = 0x1122334455667788;
            v.Tag = 9;
            m.As<Union>().Value = v;
            Console.WriteLine(Marshal.SizeOf<Union>() + " " + Marshal.ReadInt32(m, 0) + " " + Marshal.ReadByte(m, 8) + " " + v.I);
        }

        {
            Ptr m = Memory();
            Outer v = new Outer();
            v.A = 1; v.I.X = 2; v.I.Y = 3; v.Z = 4; v.D = 1.5;
            m.As<Outer>().Value = v;
            Console.WriteLine(Marshal.SizeOf<Outer>() + " " + Marshal.ReadByte(m, 0) + " " + Marshal.ReadByte(m, 4)
                + " " + Marshal.ReadInt32(m, 8) + " " + Marshal.ReadByte(m, 12) + " " + m.As<Outer>().Value.D);
        }

        Console.WriteLine(Marshal.SizeOf<Floats>());

        {
            Ptr m = Memory();
            WithBuf v = new WithBuf();
            v.Tag = 1; v.Buf[0] = 2; v.Buf[1] = 3; v.N = 4;
            m.As<WithBuf>().Value = v;
            Console.WriteLine(Marshal.SizeOf<WithBuf>() + " " + Marshal.ReadByte(m, 0) + " " + Marshal.ReadInt16(m, 2)
                + " " + Marshal.ReadInt16(m, 4) + " " + Marshal.ReadInt32(m, 8));
        }

        {
            Ptr m = Memory();
            WithPtr v = new WithPtr();
            v.Tag = 1;
            v.P = Ptr.FromInt64(4096);
            m.As<WithPtr>().Value = v;
            Console.WriteLine(Marshal.SizeOf<WithPtr>() + " " + Marshal.ReadByte(m, 0) + " " + Marshal.ReadInt64(m, 8));
        }
    }
}
