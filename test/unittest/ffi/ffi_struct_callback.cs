import System;
using System;
using System.Runtime;
using System.Runtime.InteropServices;

/* EXPECT
fill 3 -4 2.5 1 1234567890123
scale 9 -12 7.5 1234567890126
ptr 6 -8
sum 165
double 74
void 99
bool 3
free ok
*/

[StructLayout(LayoutKind.Sequential)]
public struct Point
{
    public Int32 X;
    public Int32 Y;
    public Double Weight;
    public UInt8 Flag;
    public Int64 Big;
}

public class Program
{
    [DllImport("ffi_helper", EntryPoint = "ffi_point_fill")]
    static extern void Fill(out Point p);

    [DllImport("ffi_helper", EntryPoint = "ffi_point_scale")]
    static extern void Scale(ref Point p, Int32 k);

    [DllImport("ffi_helper", EntryPoint = "ffi_point_scale")]
    static extern void ScalePtr(Ptr<Point> p, Int32 k);

    [DllImport("ffi_helper", EntryPoint = "ffi_apply_int")]
    static extern Int32 ApplyInt(Ptr f, Int32 n);

    [DllImport("ffi_helper", EntryPoint = "ffi_apply_double")]
    static extern Double ApplyDouble(Ptr f, Double a);

    [DllImport("ffi_helper", EntryPoint = "ffi_apply_void")]
    static extern void ApplyVoid(Ptr f, Ptr value);

    [DllImport("ffi_helper", EntryPoint = "ffi_apply_bool")]
    static extern Int32 ApplyBool(Ptr f, Int32 n);

    static Int32 __seen = 0;

    static Int32 Add(Int32 a, Int32 b) => a + b;
    static Double Mix(Double a, Single b, Int64 c) => a + b + c;
    static Void Store(Ptr p) { __seen = Marshal.ReadInt32(p, 0) + 1; }
    static Boolean Odd(Int32 i) => i % 2 == 1;

    public static void Main()
    {
        Point p;
        Fill(out p);
        Console.WriteLine("fill " + p.X + " " + p.Y + " " + p.Weight + " " + p.Flag + " " + p.Big);

        Scale(ref p, 3);
        Console.WriteLine("scale " + p.X + " " + p.Y + " " + p.Weight + " " + p.Big);

        Ptr<Point> heap = NativeMemory.Alloc<Point>(1);
        heap.Value = p;
        ScalePtr(heap, 2);
        Point q = heap.Value;
        Console.WriteLine("ptr " + (q.X / 3) + " " + (q.Y / 3));

        Ptr f1 = Marshal.GetFunctionPointerForDelegate<Int32, Int32, Int32>(Add);
        Console.WriteLine("sum " + ApplyInt(f1, 10));

        Ptr f2 = Marshal.GetFunctionPointerForDelegate<Double, Double, Single, Int64>(Mix);
        Console.WriteLine("double " + ApplyDouble(f2, 10.0));

        Ptr value = NativeMemory.Alloc(4);
        Marshal.WriteInt32(value, 0, 98);
        Ptr f3 = Marshal.GetFunctionPointerForDelegate<Ptr>(Store);
        ApplyVoid(f3, value);
        Console.WriteLine("void " + __seen);

        Ptr f4 = Marshal.GetFunctionPointerForDelegate<Boolean, Int32>(Odd);
        Console.WriteLine("bool " + ApplyBool(f4, 6));

        Marshal.FreeFunctionPointer(f1);
        Marshal.FreeFunctionPointer(f2);
        Marshal.FreeFunctionPointer(f3);
        Marshal.FreeFunctionPointer(f4);
        Console.WriteLine("free ok");
    }
}
