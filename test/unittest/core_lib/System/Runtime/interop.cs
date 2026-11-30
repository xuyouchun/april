// Marshal (AllocHGlobal, Read/Write, Copy, the strings in the memory) and GCHandle (Normal, Weak, Pinned).

/* EXPECT

rw 305419896 -2 200 1234567890123 120 18 305419896 8 2
copy 20 30 40
back 0 20 30 40
bytes 3 4 5 6 0
range True
utf8 195 169 True 5 0
utf16 97 19990 0 4 True
null True True
normal True 7 True
target 7 9
free False True
reuse True c b True
weak True True
pinned 11 33
write 99
string 121
errors True True

*/

import System;

using System;
using System.Runtime.InteropServices;

class Holder
{
    public Int32 Value = 7;
}

class Program
{
    // The object has no other reference when the method is left.
    static GCHandle MakeWeak()
    {
        return GCHandle.Alloc(new Holder(), GCHandleType.Weak);
    }

    [EntryPoint]
    public static void Main()
    {
        // The memory: write and read.
        Ptr memory = Marshal.AllocHGlobal(32);
        Marshal.WriteInt32(memory, 0, 305419896);
        Marshal.WriteInt16(memory, 4, -2);
        Marshal.WriteByte(memory, 6, 200);
        Marshal.WriteInt64(memory, 8, 1234567890123);
        Console.WriteLine("rw " + Marshal.ReadInt32(memory, 0) + " " + Marshal.ReadInt16(memory, 4) + " " + Marshal.ReadByte(memory, 6) + " " + Marshal.ReadInt64(memory, 8)
                          + " " + Marshal.ReadByte(memory, 0) + " " + Marshal.ReadByte(memory, 3) + " " + Marshal.ReadInt32(memory) + " " + Marshal.SizeOf<Int64>() + " " + Marshal.SizeOf<Int16>());

        // The copy.
        Int32[] numbers = new Int32[] { 10, 20, 30, 40 };
        Marshal.Copy(numbers, 1, memory, 3);
        Console.WriteLine("copy " + Marshal.ReadInt32(memory, 0) + " " + Marshal.ReadInt32(memory, 4) + " " + Marshal.ReadInt32(memory, 8));

        Int32[] back = new Int32[5];
        Marshal.Copy(memory, back, 2, 3);
        Console.WriteLine("back " + back[0] + " " + back[2] + " " + back[3] + " " + back[4]);

        UInt8[] bytes = new UInt8[] { 1, 2, 3, 4, 5, 6 };
        Marshal.Copy(bytes, 2, memory, 4);
        UInt8[] bytesBack = new UInt8[6];
        Marshal.Copy(memory, bytesBack, 0, 4);
        Console.WriteLine("bytes " + bytesBack[0] + " " + bytesBack[1] + " " + bytesBack[2] + " " + bytesBack[3] + " " + bytesBack[4]);

        Boolean range = false;
        try
        {
            Marshal.Copy(numbers, 3, memory, 3);
        }
        catch (OutOfRangeException)
        {
            range = true;
        }

        Console.WriteLine("range " + range);
        Marshal.FreeHGlobal(memory);

        // The strings.
        Ptr utf8 = Marshal.StringToHGlobalUTF8("héllo 世界");
        Console.WriteLine("utf8 " + Marshal.ReadByte(utf8, 1) + " " + Marshal.ReadByte(utf8, 2) + " " + (Marshal.PtrToStringUTF8(utf8) == "héllo 世界") + " "
                          + Marshal.PtrToStringUTF8(utf8, 6).Length + " " + Marshal.ReadByte(utf8, 13));
        Marshal.FreeHGlobal(utf8);

        Ptr utf16 = Marshal.StringToHGlobalUni("abc世");
        Console.WriteLine("utf16 " + Marshal.ReadInt16(utf16, 0) + " " + Marshal.ReadInt16(utf16, 6) + " " + Marshal.ReadInt16(utf16, 8) + " " + Marshal.PtrToStringUni(utf16).Length
                          + " " + (Marshal.PtrToStringUni(utf16, 2) == "ab"));
        Marshal.FreeHGlobal(utf16);

        Console.WriteLine("null " + Marshal.StringToHGlobalUTF8(null).IsNull + " " + (Marshal.PtrToStringUTF8(Ptr.Null) == null));

        // GCHandle: Normal keeps the object, the target can change.
        Holder holder = new Holder();
        GCHandle normal = GCHandle.Alloc(holder);
        Ptr number = normal.ToPtr();
        holder = null;
        GC.Collect();
        GCHandle same = GCHandle.FromPtr(number);
        Holder found = (Holder)same.Target;
        Console.WriteLine("normal " + normal.IsAllocated + " " + found.Value + " " + (normal == same));

        found.Value = 9;
        normal.Target = new Holder();
        Console.WriteLine("target " + ((Holder)normal.Target).Value + " " + found.Value);

        normal.Free();
        Boolean freed = false;
        try
        {
            Object o = normal.Target;
        }
        catch (InvalidOperationException)
        {
            freed = true;
        }

        Console.WriteLine("free " + normal.IsAllocated + " " + freed);

        // The slots are used again.
        GCHandle a = GCHandle.Alloc("a");
        GCHandle b = GCHandle.Alloc("b");
        a.Free();
        GCHandle c = GCHandle.Alloc("c");
        Console.WriteLine("reuse " + (c == a) + " " + (String)c.Target + " " + (String)b.Target + " " + a.IsAllocated);
        b.Free();
        c.Free();

        // Weak: the object can be collected.
        GCHandle weak = MakeWeak();
        Holder alive = new Holder();
        GCHandle weakAlive = GCHandle.Alloc(alive, GCHandleType.Weak);
        GC.Collect();
        Console.WriteLine("weak " + (weak.Target == null) + " " + (weakAlive.Target != null));
        weak.Free();
        weakAlive.Free();
        GC.KeepAlive(alive);

        // Pinned: the address of the data.
        Int32[] items = new Int32[] { 11, 22, 33 };
        GCHandle pinned = GCHandle.Alloc(items, GCHandleType.Pinned);
        Ptr address = pinned.AddrOfPinnedObject();
        Console.WriteLine("pinned " + Marshal.ReadInt32(address, 0) + " " + Marshal.ReadInt32(address, 8));
        Marshal.WriteInt32(address, 4, 99);
        Console.WriteLine("write " + items[1]);
        pinned.Free();

        GCHandle text = GCHandle.Alloc("xyz", GCHandleType.Pinned);
        Console.WriteLine("string " + Marshal.ReadInt16(text.AddrOfPinnedObject(), 2));
        text.Free();

        Boolean notBlittable = false;
        try
        {
            GCHandle.Alloc(new Holder(), GCHandleType.Pinned);
        }
        catch (ArgumentException)
        {
            notBlittable = true;
        }

        Boolean notPinned = false;
        GCHandle plain = GCHandle.Alloc(items);
        try
        {
            plain.AddrOfPinnedObject();
        }
        catch (InvalidOperationException)
        {
            notPinned = true;
        }

        plain.Free();
        Console.WriteLine("errors " + notBlittable + " " + notPinned);
    }
}
