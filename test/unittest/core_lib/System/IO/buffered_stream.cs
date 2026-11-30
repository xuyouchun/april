// BufferedStream: many small reads and writes are a few big ones of the stream under it; the reads and the writes can be mixed; Seek, Position,
// Length, SetLength, Flush and Close.

/* EXPECT

write 0 0 10 10
flushed 1 10
more 3 42
big 5 150
closed 1 False
read 4950 4 -1 100
bigread 50 1 49
position 2 16
seek 12 12 99 99 -1
set 5 6
mixed 0 3 0 99 98 3 4
setlength 3 3
disposed True False

*/

import System;

using System;
using System.IO;

// A memory stream that counts the operations that reach it.
class Counting : MemoryStream
{
    public Int32 Reads;
    public Int32 Writes;
    public Int32 Closed;

    public override Int32 Read(UInt8[] buffer, Int32 offset, Int32 count) { Reads++; return base.Read(buffer, offset, count); }

    public override Void Write(UInt8[] buffer, Int32 offset, Int32 count) { Writes++; base.Write(buffer, offset, count); }

    public override Void Close() { Closed++; base.Close(); }
}

class Program
{
    static UInt8[] Numbers(Int32 count)
    {
        UInt8[] a = new UInt8[count];
        for (Int32 i = 0; i < count; i++)
            a[i] = (UInt8)(i % 251);

        return a;
    }

    [EntryPoint]
    public static void Main()
    {
        // Small writes are one big write.
        Counting c1 = new Counting();
        BufferedStream w = new BufferedStream(c1, 16);
        for (Int32 i = 0; i < 10; i++)
            w.WriteByte((UInt8)i);
        Console.WriteLine("write " + c1.Writes + " " + c1.Length + " " + w.Position + " " + w.Length);
        w.Flush();
        Console.WriteLine("flushed " + c1.Writes + " " + c1.Length);
        for (Int32 i = 0; i < 40; i++)
            w.WriteByte((UInt8)(i + 10));
        Console.WriteLine("more " + c1.Writes + " " + c1.Length);
        w.Write(Numbers(100), 0, 100);
        Console.WriteLine("big " + c1.Writes + " " + w.Position);
        w.Close();
        Console.WriteLine("closed " + c1.Closed + " " + w.CanWrite);

        // Small reads are a few big ones.
        Counting c2 = new Counting();
        c2.Write(Numbers(100), 0, 100);
        c2.Position = 0;
        c2.Reads = 0;
        BufferedStream r = new BufferedStream(c2, 32);
        Int32 sum = 0;
        for (Int32 i = 0; i < 100; i++)
            sum += r.ReadByte();
        Console.WriteLine("read " + sum + " " + c2.Reads + " " + r.ReadByte() + " " + r.Position);

        // A read as big as the buffer is not buffered.
        c2.Position = 0;
        c2.Reads = 0;
        BufferedStream r2 = new BufferedStream(c2, 8);
        UInt8[] big = new UInt8[50];
        Int32 got = r2.Read(big, 0, 50);
        Console.WriteLine("bigread " + got + " " + c2.Reads + " " + big[49]);

        // Seek and Position: the bytes that were read ahead are not counted.
        c2.Position = 0;
        BufferedStream r3 = new BufferedStream(c2, 16);
        r3.ReadByte();
        r3.ReadByte();
        Console.WriteLine("position " + r3.Position + " " + c2.Position);
        r3.Seek(10, SeekOrigin.Current);
        Console.WriteLine("seek " + r3.Position + " " + r3.ReadByte() + " " + r3.Seek(-1, SeekOrigin.End) + " " + r3.ReadByte() + " " + r3.ReadByte());
        r3.Position = 5;
        Console.WriteLine("set " + r3.ReadByte() + " " + r3.Position);

        // The reads and the writes are mixed.
        MemoryStream m = new MemoryStream(Numbers(10));
        BufferedStream b = new BufferedStream(m, 4);
        Int32 b0 = b.ReadByte();
        b.WriteByte(99);
        b.WriteByte(98);
        Int32 b3 = b.ReadByte();
        b.Flush();
        UInt8[] all = m.ToArray();
        Console.WriteLine("mixed " + b0 + " " + b3 + " " + all[0] + " " + all[1] + " " + all[2] + " " + all[3] + " " + all[4]);

        b.SetLength(3);
        Console.WriteLine("setlength " + m.Length + " " + b.Length);

        Boolean threw = false;
        b.Close();
        try { b.ReadByte(); } catch (ObjectDisposedException) { threw = true; }
        Console.WriteLine("disposed " + threw + " " + b.CanRead);
    }
}
