import System;
using System;
using System.Runtime;
using System.Runtime.InteropServices;

/* EXPECT
called 1
*/

public class Program
{
    [DllImport("ffi_helper", EntryPoint = "ffi_apply_void")]
    static extern void ApplyVoid(Ptr f, Ptr value);

    static Int32 __count = 0;
    static Void Live() { __count++; }

    static Ptr __code;

    public static void Main()
    {
        __code = Marshal.GetFunctionPointerForDelegate(Live);
        ApplyVoid(__code, Ptr.FromInt64(0));
        Console.WriteLine("called " + __count);
    }
}
