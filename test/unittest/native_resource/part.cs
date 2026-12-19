using System;
using System.Runtime;
using System.Runtime.InteropServices;

class Part
{
    [DllImport("nativepart")] public static extern Int32 part_abi_version();
    [DllImport("nativepart")] public static extern Int32 part_add(Int32 a, Int32 b);
    [DllImport("nativepart")] public static extern Int64 part_sum(Ptr values, Int32 count);
    [DllImport("nativepart")] public static extern void part_fill(Ptr values, Int32 count);

    [EntryPoint] public static void Main()
    {
        try
        {
            Console.WriteLine(part_abi_version());
            Console.WriteLine(part_add(40, 2));

            Ptr<Int32> buffer = NativeMemory.Alloc(5 * 4).As<Int32>();
            part_fill(buffer, 5);
            Console.WriteLine(buffer[4]);
            Console.WriteLine(part_sum(buffer, 5));
            NativeMemory.Free(buffer);
        }
        catch (Exception e)
        {
            Console.WriteLine("error: " + e.Message);
        }
    }
}
